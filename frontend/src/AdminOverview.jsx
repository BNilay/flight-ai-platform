import { useEffect, useState } from 'react'
import { getAdminOverview } from './api'
import AdminReservations from './AdminReservations'
import AdminCampaigns from './AdminCampaigns'

export default function AdminOverview() {
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [view, setView] = useState('overview')
  useEffect(() => {
    const controller = new AbortController()
    getAdminOverview(controller.signal).then(setData)
      .catch((err) => { if (!controller.signal.aborted) setError(err.status === 403 || err.status === 401 ? 'Bu alana erişim yetkin bulunmuyor.' : 'Genel bakış bilgileri alınamadı.') })
    return () => controller.abort()
  }, [])
  const number = (value) => new Intl.NumberFormat('tr-TR').format(value)
  if (view === 'reservations') return <AdminReservations onBack={() => setView('overview')} />
  if (view === 'campaigns') return <AdminCampaigns role={data.role} airline={data.airline} onBack={() => setView('overview')} />
  return <section className="search-section admin-panel" aria-labelledby="admin-overview-title">
    <p className="admin-eyebrow">YÖNETİM PANELİ</p>
    <h2 id="admin-overview-title">Genel bakış</h2>
    {error && <p className="error" role="alert">{error}</p>}
    {!error && !data && <p role="status">Bilgiler yükleniyor…</p>}
    {data && <>
      <p className="admin-role">{data.role === 'GeneralAdmin' ? 'Genel admin · Tüm sistem' : `Havayolu yöneticisi · ${data.airline}`}</p>
      <p className="hint">Bu veriler simülasyon kayıtlarına aittir.</p>
      <div className="admin-actions"><button type="button" className="secondary" onClick={() => setView('reservations')}>Rezervasyonları görüntüle →</button>
      <button type="button" className="secondary" onClick={() => setView('campaigns')}>Kampanyaları yönet →</button></div>
      <div className="admin-metrics">
        {data.userCount != null && <div><span>Kayıtlı kullanıcı</span><strong>{number(data.userCount)}</strong></div>}
        {data.flightOfferCount != null && <div><span>Önümüzdeki 49 günlük uçuş teklifi</span><strong>{number(data.flightOfferCount)}</strong></div>}
        <div><span>Toplam rezervasyon</span><strong>{number(data.reservations.total)}</strong></div>
        <div><span>Bekleyen rezervasyon</span><strong>{number(data.reservations.pending)}</strong></div>
        <div><span>Onaylanan rezervasyon</span><strong>{number(data.reservations.confirmed)}</strong></div>
        <div><span>Süresi dolan rezervasyon</span><strong>{number(data.reservations.expired)}</strong></div>
        {data.reservations.campaignUsed != null && <div><span>Kampanya kullanılan rezervasyon</span><strong>{number(data.reservations.campaignUsed)}</strong></div>}
      </div>
      {data.role === 'AirlineManager' && <p className="hint">Gidiş veya dönüşü bu havayoluna ait rezervasyonlar bir kez sayılır.</p>}
    </>}
  </section>
}
