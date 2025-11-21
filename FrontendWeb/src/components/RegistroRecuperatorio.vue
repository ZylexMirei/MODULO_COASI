<script setup>
import { ref, onMounted } from 'vue'
import http from '../api/http'
import { useRouter } from 'vue-router'

const router = useRouter()

// helper: default local datetime for input type=datetime-local
const defaultLocalDatetime = () => {
  const dt = new Date()
  const pad = (n) => (n < 10 ? '0' + n : '' + n)
  return dt.getFullYear() + '-' + pad(dt.getMonth() + 1) + '-' + pad(dt.getDate()) + 'T' + pad(dt.getHours()) + ':' + pad(dt.getMinutes())
}

// Campos (v-model)
const docenteId = ref('')
const materiaId = ref('')
const carreraId = ref('')
const asistencia = ref('Retraso')
const aula = ref('')
const fechaHora = ref(defaultLocalDatetime()) // default to today and current time
const bloque = ref('') // nuevo campo opcional

// Catálogos
const docentes = ref([])
const materias = ref([])
const carreras = ref([])

// Historial
const history = ref([])
const selectedRecordId = ref(null)

const loading = ref(false)
const lastCreatedId = ref(null)

// Helpers para endpoints (intentar dos nombres comunes)
const tryGet = async (path) => {
  try {
    return await http.get(path)
  } catch (err) {
    return null
  }
}

const tryPost = async (path, payload) => {
  try {
    return await http.post(path, payload)
  } catch (err) {
    return null
  }
}

const tryDelete = async (path) => {
  try {
    return await http.delete(path)
  } catch (err) {
    return null
  }
}

async function loadCatalogs() {
  try {
    const [docRes, matRes, carRes] = await Promise.all([
      tryGet('/api/docentes'),
      tryGet('/api/materias'),
      tryGet('/api/carreras')
    ])
    docentes.value = docRes?.data || []
    materias.value = matRes?.data || []
    carreras.value = carRes?.data?.length ? carRes.data : [{ id: 1, nombre: 'Ing. de Sistemas' }]
  } catch (e) {
    console.error('No se pudieron cargar catálogos', e)
  }
}

async function loadHistory() {
  try {
    const res1 = await tryGet('/api/attendances')
    const res2 = await tryGet('/api/recoveries')
    const res = res1?.data ? res1 : res2
    history.value = res?.data || []
  } catch (e) {
    console.error('No se pudo cargar historial', e)
    history.value = []
  }
}

onMounted(async () => {
  // ensure fechaHora has today's value if empty
  if (!fechaHora.value) fechaHora.value = defaultLocalDatetime()
  await loadCatalogs()
  await loadHistory()
})

async function submitForm() {
  try {
    loading.value = true

    if (!docenteId.value || !materiaId.value || !fechaHora.value) {
      alert('Complete Docente, Materia y Fecha/Hora')
      return
    }

    const payload = {
      docenteId: Number(docenteId.value),
      materiaId: Number(materiaId.value),
      fechaRecuperacion: new Date(fechaHora.value).toISOString(),
      motivo: asistencia.value,
      aula: aula.value || null,
      paralelo: bloque.value || null,
      carreraId: carreraId.value ? Number(carreraId.value) : null,
      estado: asistencia.value
    }

    // intentar crear en /api/recoveries primero
    let res = await tryPost('/api/recoveries', payload)
    if (!res) res = await tryPost('/api/attendances', payload)

    if (res && (res.status === 201 || res.status === 200)) {
      alert('Registro guardado con éxito')
      // limpiar formulario (fecha se mantiene en hoy)
      docenteId.value = ''
      materiaId.value = ''
      carreraId.value = ''
      asistencia.value = 'Retraso'
      aula.value = ''
      // keep fechaHora at defaultLocalDatetime to reflect "today"
      fechaHora.value = defaultLocalDatetime()
      bloque.value = ''
      lastCreatedId.value = res.data?.id ?? null
      await loadHistory()
    } else {
      alert('Se envió la solicitud, verifique la respuesta del servidor')
    }
  } catch (e) {
    console.error(e)
    const msg = e?.response?.data?.message || 'No se pudo registrar la asistencia'
    alert(msg)
  } finally {
    loading.value = false
  }
}

async function eliminar() {
  try {
    if (!lastCreatedId.value) {
      // si no hay id creado recientemente, solo limpiar el formulario
      docenteId.value = ''
      materiaId.value = ''
      carreraId.value = ''
      asistencia.value = 'Retraso'
      aula.value = ''
      fechaHora.value = defaultLocalDatetime()
      bloque.value = ''
      alert('Formulario limpiado')
      return
    }

    const confirmDel = confirm('¿Seguro que desea eliminar el último registro creado?')
    if (!confirmDel) return

    loading.value = true
    let res = await tryDelete(`/api/recoveries/${lastCreatedId.value}`)
    if (!res) res = await tryDelete(`/api/attendances/${lastCreatedId.value}`)

    if (res && (res.status === 200 || res.status === 204)) {
      alert('Registro eliminado')
      lastCreatedId.value = null
      docenteId.value = ''
      materiaId.value = ''
      carreraId.value = ''
      asistencia.value = 'Retraso'
      aula.value = ''
      fechaHora.value = defaultLocalDatetime()
      bloque.value = ''
      await loadHistory()
    } else {
      alert('No se pudo eliminar el registro en el servidor')
    }
  } catch (e) {
    console.error(e)
    const msg = e?.response?.data?.message || 'Error al eliminar'
    alert(msg)
  } finally {
    loading.value = false
  }
}

function goHistorial() {
  router.push({ name: 'Historial' })
}

// Seleccionar un registro del historial para eliminar o para cargar en el formulario
function selectRecord(rec) {
  selectedRecordId.value = rec.id
  docenteId.value = rec.docenteId ?? rec.docente?.id ?? (rec.docenteId || '')
  materiaId.value = rec.materiaId ?? rec.materia?.id ?? (rec.materiaId || '')
  carreraId.value = rec.carreraId ?? rec.carrera?.id ?? (rec.carreraId || '')
  asistencia.value = rec.asistencia ?? rec.estado ?? 'Retraso'
  aula.value = rec.aula ?? ''
  bloque.value = rec.paralelo ?? ''
  const f = rec.fechaRecuperacion ?? rec.fecha ?? rec.createdAt ?? rec.date
  if (f) {
    const dt = new Date(f)
    const pad = (n) => (n < 10 ? '0' + n : '' + n)
    const local = dt.getFullYear() + '-' + pad(dt.getMonth() + 1) + '-' + pad(dt.getDate()) + 'T' + pad(dt.getHours()) + ':' + pad(dt.getMinutes())
    fechaHora.value = local
  }
}

async function deleteSelected() {
  if (!selectedRecordId.value) {
    alert('Seleccione un registro del historial para eliminar')
    return
  }
  const ok = confirm('¿Eliminar el registro seleccionado?')
  if (!ok) return

  loading.value = true
  try {
    let res = await tryDelete(`/api/recoveries/${selectedRecordId.value}`)
    if (!res) res = await tryDelete(`/api/attendances/${selectedRecordId.value}`)
    if (res && (res.status === 200 || res.status === 204)) {
      alert('Registro eliminado')
      selectedRecordId.value = null
      await loadHistory()
    } else {
      alert('No se pudo eliminar el registro en el servidor')
    }
  } catch (e) {
    console.error(e)
    alert('Error al eliminar')
  } finally {
    loading.value = false
  }
}

function getDocenteName(rec) {
  return rec?.docente?.nombre || rec?.docenteNombre || rec?.docenteId || 'Docente'
}
function getMateriaName(rec) {
  return rec?.materia?.nombre || rec?.materiaNombre || rec?.materiaId || 'Materia'
}
function getAssistance(rec) {
  return rec?.asistencia || rec?.estado || ''
}
function formatDate(rec) {
  const f = rec?.fechaRecuperacion ?? rec?.fecha ?? rec?.createdAt ?? rec?.date
  const date = f ? new Date(f) : new Date()
  try {
    return date.toLocaleString()
  } catch (e) {
    return ''
  }
}
</script>

<template>
  <div class="control-page">
    <header class="topbar">
      <div class="brand-area">
        <div class="brand-logo">UNIFRANZ</div>
        <div class="brand-title">Control de Asistencia Docente</div>
      </div>
      <div class="top-actions">
        <!-- Historial botón en top-right, estilo naranja redondeado -->
        <button class="btn historial-btn" @click="goHistorial">Historial</button>
      </div>
    </header>

    <main class="container">
      <div class="card control-card">
        <div class="card-head">
          <h2>Control de Asistencias</h2>
          <p class="muted">Registro y consulta de asistencias docentes - Tiempo real</p>
        </div>

        <div class="filters">
          <div class="filter">
            <label>Fecha</label>
            <input type="datetime-local" v-model="fechaHora" readonly class="filter-input" />
          </div>
          <div class="filter">
            <label>Bloque</label>
            <select v-model="bloque" class="filter-input">
              <option value="">--</option>
              <option value="A">Bloque A</option>
              <option value="B">Bloque B</option>
            </select>
          </div>
          <div class="filter">
            <label>Estado</label>
            <select v-model="asistencia" class="filter-input">
              <option>Presente</option>
              <option>Retraso</option>
              <option>Ausente</option>
            </select>
          </div>
          <div class="filter action-filter">
            <label>&nbsp;</label>
            <button class="btn primary" @click.prevent="loadHistory">Actualizar</button>
          </div>
        </div>

        <div class="totals-row">
          <div class="total">Total Docentes<span>0</span></div>
          <div class="total">Presente<span>0</span></div>
          <div class="total">Retraso<span>0</span></div>
          <div class="total">Ausente<span>0</span></div>
          <div class="total">Licencia<span>0</span></div>
        </div>

        <div class="content-area">
          <section class="form-section">
            <!-- pequeño formulario lateral (oculto en la imagen principal) -->
            <div class="mini-form">
              <label>Docente</label>
              <select v-model="docenteId" class="mini-input">
                <option value="" disabled>Seleccione un docente</option>
                <option v-for="d in docentes" :key="d.id" :value="d.id">{{ d.nombre }}</option>
              </select>

              <label>Materia</label>
              <select v-model="materiaId" class="mini-input">
                <option value="" disabled>Materia</option>
                <option v-for="m in materias" :key="m.id" :value="m.id">{{ m.nombre }}</option>
              </select>

              <label>Aula</label>
              <input v-model="aula" class="mini-input" placeholder="Aula" />

              <div class="mini-actions">
                <button class="btn primary" @click.prevent="submitForm">Guardar</button>
                <button class="btn danger" @click.prevent="eliminar">Eliminar</button>
              </div>
            </div>
          </section>

          <section class="table-section">
            <table class="main-table">
              <thead>
                <tr>
                  <th>DOCENTE</th>
                  <th>AULA</th>
                  <th>CARRERA</th>
                  <th>MATERIA</th>
                  <th>ASISTENCIA</th>
                  <th>FECHA</th>
                </tr>
              </thead>
              <tbody>
                <tr v-if="!history.length">
                  <td colspan="6" class="empty">No hay registros</td>
                </tr>
                <tr v-for="rec in history" :key="rec.id" @click="selectRecord(rec)" class="row-item">
                  <td>{{ getDocenteName(rec) }}</td>
                  <td>{{ rec.aula || '-' }}</td>
                  <td>{{ rec.carreraId || '-' }}</td>
                  <td>{{ getMateriaName(rec) }}</td>
                  <td>{{ getAssistance(rec) }}</td>
                  <td>{{ formatDate(rec) }}</td>
                </tr>
              </tbody>
            </table>
          </section>

          <aside class="side-actions">
            <button class="btn side">Editar</button>
            <button class="btn side primary">Guardar</button>
            <button class="btn side danger">Eliminar</button>
          </aside>
        </div>
      </div>
    </main>
  </div>
</template>

<style>
:root { --naranja: #ff6a00; --naranja-dark: #f26522; --muted: #f8f6f4 }
*{box-sizing:border-box}
body{font-family:Inter, system-ui, -apple-system, 'Segoe UI', Roboto, 'Helvetica Neue', Arial}
.topbar{display:flex;align-items:center;justify-content:space-between;padding:12px 20px;background:var(--naranja);color:#fff}
.brand-area{display:flex;flex-direction:column}
.brand-logo{font-weight:900}
.brand-title{font-size:14px}
.container{padding:18px}
.control-card{background:#fff;border-radius:8px;padding:18px;box-shadow:0 8px 30px rgba(0,0,0,0.06)}
.card-head h2{margin:0;font-size:22px}
.card-head .muted{color:#666;margin-top:6px}
.filters{display:flex;gap:12px;margin:14px 0;align-items:end}
.filter{display:flex;flex-direction:column}
.filter label{font-weight:800;color:#333;font-size:13px;margin-bottom:6px}
.filter-input{padding:10px;border-radius:8px;border:1px solid rgba(0,0,0,0.08)}
.action-filter .btn{height:42px}
.totals-row{display:flex;gap:12px;margin:12px 0}
.total{background:linear-gradient(90deg, #fff, #fff);border-radius:8px;padding:12px 16px;flex:1;border:1px solid rgba(0,0,0,0.04);font-weight:800}
.total span{display:block;font-size:20px;margin-top:6px;color:var(--naranja)}
.content-area{display:flex;gap:18px;align-items:flex-start}
.form-section{width:320px}
.mini-form{display:flex;flex-direction:column;gap:8px}
.mini-input{padding:10px;border-radius:8px;border:1px solid rgba(0,0,0,0.06)}
.mini-actions{display:flex;gap:8px;margin-top:10px}
.table-section{flex:1}
.main-table{width:100%;border-collapse:collapse;background:#fff}
.main-table thead th{background:#fbf7f6;padding:12px;text-align:left;border-bottom:1px solid rgba(0,0,0,0.06);font-weight:800}
.main-table tbody td{padding:12px;border-bottom:1px solid rgba(0,0,0,0.04)}
.empty{text-align:center;padding:20px;color:#777}
.side-actions{display:flex;flex-direction:column;gap:12px;width:160px}
.btn{border:none;padding:10px 14px;border-radius:8px;cursor:pointer;font-weight:800}
.btn.primary{background:linear-gradient(90deg,var(--naranja-dark),var(--naranja));color:#000}
.btn.danger{background:#fff1f0;color:#a61b1b;border:1px solid rgba(166,27,27,0.08)}
.btn.side{background:#fff;border:1px solid rgba(0,0,0,0.06);height:48px}
.historial-btn{background:linear-gradient(90deg,var(--naranja-dark),var(--naranja));color:#fff;border:none;padding:8px 14px;border-radius:20px;font-weight:800;cursor:pointer}
@media (max-width:900px){.content-area{flex-direction:column}.form-section{width:100%}.side-actions{flex-direction:row;width:100%;justify-content:space-around}}
</style>
