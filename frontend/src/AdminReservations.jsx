import { useEffect, useState } from 'react'
import { getAdminReservations } from './api'

const statuses = { pending: 'Bekliyor', confirmed: 'Onaylandı', expired: 'Süresi doldu' }
const money = (amount) => new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 }).format(amount)
const initialFilters = { date: '', status: '', flightCode: '' }

export default function AdminReservations({ onBack }) {
  const [form, setForm] = useState(initialFilters)
  const [filters, setFilters] = useState(initialFilters)
  const [page, setPage] = useState(1)
  const [data, setData] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    getAdminReservations({ ...filters, page }, controller.signal).then((result) => { setData(result); setError('') })
      .catch((err) => { if (!controller.signal.aborted) { setData(null); setError(err.status === 401 || err.status === 403 ? 'Bu alana erişim yetkin bulunmuyor.' : err.message || 'Rezervasyonlar alınamadı.') } })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [filters, page])
  function submit(event) { event.preventDefault(); setLoading(true); setPage(1); setFilters({ ...form }) }
  function changePage(nextPage) { setLoading(true); setPage(nextPage) }
  return <section className="search-section admin-panel" aria-labelledby="admin-reservations-title">
    <div className="section-header"><h2 id="admin-reservations-title">Yönetim · Rezervasyonlar</h2><button type="button" className="secondary" onClick={onBack}>Genel bakışa dön</button></div>
    <p className="hint">Bu kayıtlar simülasyondur. Tarih ve uçuş kodu filtreleri, görmeye yetkili olduğun uçuşlara uygulanır.</p>
    <form className="search-form admin-filters admin-filter-panel" onSubmit={submit}>
      <label>Uçuş tarihi<input type="date" value={form.date} onChange={(e) => setForm({ ...form, date: e.target.value })} /></label>
      <label>Durum<select value={form.status} onChange={(e) => setForm({ ...form, status: e.target.value })}><option value="">Tümü</option><option value="pending">Bekliyor</option><option value="confirmed">Onaylandı</option><option value="expired">Süresi doldu</option></select></label>
      <label>Uçuş kodu<input maxLength={50} placeholder="Örn. I5-775" value={form.flightCode} onChange={(e) => setForm({ ...form, flightCode: e.target.value })} /></label>
      <button type="submit" disabled={loading}>Filtrele</button>
    </form>
    {loading && <p role="status">Rezervasyonlar yükleniyor…</p>}
    {error && <p className="error" role="alert">{error}</p>}
    {!loading && data && <>
      <p>{data.total} rezervasyon bulundu.</p>
      {data.role === 'AirlineManager' && <p className="hint">Yalnızca {data.airline} uçuşları ve bu uçuşların indirim öncesi tutarları gösterilir.</p>}
      {data.reservations.length === 0 ? <p>Bu filtrelere uygun rezervasyon bulunamadı.</p> : <ul className="flight-list">{data.reservations.map((reservation) => <li className="reservation-item" key={reservation.id}>
        <div className="section-header"><strong>Rezervasyon no: {reservation.id}</strong><span className={`reservation-status ${reservation.status}`}>{statuses[reservation.status]}</span></div>
        <p>Yolcu: {reservation.passengerFirstName ? `${reservation.passengerFirstName} ${reservation.passengerLastName || ''}` : 'Bilgi bulunmuyor'}</p>
        {reservation.legs.map((leg) => <div className="admin-leg" key={leg.direction}>
          <strong>{leg.direction === 0 ? 'Gidiş' : 'Dönüş'} · {leg.airline} · {leg.flightCode}</strong>
          <p>{leg.originCity} → {leg.destinationCity} · {leg.departureDate} · {leg.cabinClass === 'Economy' ? 'Ekonomi' : leg.cabinClass}</p>
          <p>Uçuş: {money(leg.price)} {reservation.currency} · Ek bagaj: {leg.extraBaggageKg == null ? 'Bilgi yok' : `${leg.extraBaggageKg} kg (${money(leg.baggageFee || 0)} ${reservation.currency})`} · Koltuk: {leg.seatNumber || 'Seçilmedi'}{leg.seatFee != null ? ` (${money(leg.seatFee)} ${reservation.currency})` : ''}</p>
          {data.role === 'AirlineManager' && leg.baggageFee != null && leg.seatFee != null && <p>Bu uçuşun indirim öncesi toplamı: {money(leg.price + leg.baggageFee + leg.seatFee)} {reservation.currency}</p>}
        </div>)}
        {reservation.totalPrice != null && <p>Kampanya indirimi: {money(reservation.discountAmount)} {reservation.currency} · <strong>Toplam: {money(reservation.totalPrice)} {reservation.currency}</strong></p>}
      </li>)}</ul>}
      {data.totalPages > 1 && <nav className="pagination" aria-label="Rezervasyon sayfaları"><button type="button" className="secondary" disabled={page <= 1} onClick={() => changePage(page - 1)}>Önceki</button><span>Sayfa {page} / {data.totalPages}</span><button type="button" className="secondary" disabled={page >= data.totalPages} onClick={() => changePage(page + 1)}>Sonraki</button></nav>}
    </>}
  </section>
}
