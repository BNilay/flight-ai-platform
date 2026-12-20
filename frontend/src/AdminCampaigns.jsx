import { useEffect, useRef, useState } from 'react'
import { getAdminCampaigns, saveAdminCampaign } from './api'

const blank = { name: '', segment: 0, percent: 10, condition: 'all', airline: '', active: true }
const segments = ['Ekonomi odaklı', 'Direkt uçuş odaklı', 'Business odaklı', 'Sık seyahat eden']
const conditions = { all: 'Tüm uçuşlar', economy: 'Ekonomi', business: 'Business', direct: 'Direkt uçuş' }

export default function AdminCampaigns({ role, airline, onBack }) {
  const [items, setItems] = useState(null)
  const [form, setForm] = useState(blank)
  const [editing, setEditing] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const editor = useRef(null)
  const campaignName = useRef(null)
  async function load() {
    try { setItems(await getAdminCampaigns()) } catch (err) { setError(err.message) }
  }
  useEffect(() => { let active = true; getAdminCampaigns().then((data) => { if (active) setItems(data) }).catch((err) => { if (active) setError(err.message) }); return () => { active = false } }, [])
  function editCampaign(item) {
    setEditing(item.id)
    setForm({ ...item, airline: item.airline || '' })
    editor.current?.scrollIntoView({ behavior: 'smooth', block: 'start' })
    campaignName.current?.focus({ preventScroll: true })
  }
  async function submit(event) {
    event.preventDefault()
    setBusy(true); setError('')
    try {
      await saveAdminCampaign({ ...form, segment: Number(form.segment), percent: Number(form.percent) }, editing)
      setForm(blank); setEditing(null); await load()
    } catch (err) { setError(err.message) } finally { setBusy(false) }
  }
  return <section className="search-section admin-panel">
    <div className="section-header"><h2>Kampanya yönetimi</h2><button type="button" className="secondary" onClick={onBack}>Genel bakışa dön</button></div>
    <p className="hint">Değişiklikler yeni rezervasyonlarda geçerlidir. Mevcut rezervasyonların kampanya tutarı süreleri boyunca korunur.</p>
    {role === 'AirlineManager' && <p>Havayolu: {airline}</p>}
    {error && <p className="error" role="alert">{error}</p>}
    {!items && <p>Yükleniyor…</p>}
    {items?.length === 0 && <p>Henüz kampanya bulunmuyor.</p>}
    <div className="admin-campaign-list">{items?.map((item) => <div key={item.id} className="admin-campaign-card">
      <div className="section-header"><strong>{item.name} · %{item.percent}</strong><span className={`admin-campaign-status ${item.active ? 'active' : 'inactive'}`}>{item.active ? 'Aktif' : 'Pasif'}</span></div>
      <p>{segments[item.segment]} · {conditions[item.condition]} · {item.airline || 'Tüm havayolları'}</p>
      <button type="button" className="secondary" onClick={() => editCampaign(item)}>Düzenle</button>
    </div>)}</div>
    <div className="admin-campaign-editor" ref={editor}>
    <h3>{editing ? 'Kampanyayı düzenle' : 'Yeni kampanya'}</h3>
    <form className="admin-campaign-form" onSubmit={submit}>
      <label>Kampanya adı<input ref={campaignName} required maxLength={200} value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} /></label>
      <label>Müşteri segmenti<select value={form.segment} onChange={(e) => setForm({ ...form, segment: Number(e.target.value) })}>{segments.map((name, i) => <option key={name} value={i}>{name}</option>)}</select></label>
      <label>İndirim yüzdesi<input type="number" min="1" max="100" required value={form.percent} onChange={(e) => setForm({ ...form, percent: e.target.value })} /></label>
      <label>Uçuş koşulu<select value={form.condition} onChange={(e) => setForm({ ...form, condition: e.target.value })}>{Object.entries(conditions).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select></label>
      {role === 'GeneralAdmin' && !editing && <label>Havayolu (tüm havayolları için boş bırak)<input maxLength={100} value={form.airline} onChange={(e) => setForm({ ...form, airline: e.target.value })} /></label>}
      <label className="checkbox-label"><input type="checkbox" checked={form.active} onChange={(e) => setForm({ ...form, active: e.target.checked })} /> Kampanya aktif</label>
      <button disabled={busy} type="submit">{busy ? 'Kaydediliyor…' : 'Kaydet'}</button>
      {editing && <button type="button" className="secondary" onClick={() => { setEditing(null); setForm(blank) }}>Vazgeç</button>}
    </form>
    </div>
  </section>
}
