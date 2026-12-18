import { useEffect, useState } from 'react'
import { confirmReservation, getReservations } from './api'
import DiscoveryRoutes from './DiscoveryRoutes'

const labels = { pending: 'Bekliyor', confirmed: 'Onaylandı', expired: 'Süresi doldu' }
const time = (value) => new Date(value).toLocaleString('tr-TR', { timeZone: 'Europe/Istanbul' })

export default function Reservations({ onChooseRoute }) {
  const [data, setData] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState(null)
  const [refresh, setRefresh] = useState(0)
  const [message, setMessage] = useState('')
  const [discoveryId, setDiscoveryId] = useState(null)

  useEffect(() => {
    const controller = new AbortController()
    getReservations(controller.signal)
      .then((result) => setData(result))
      .catch((err) => { if (!controller.signal.aborted) setError(err.status === 401 ? 'Rezervasyonlarını görmek için yeniden giriş yap.' : 'Rezervasyonların alınamadı. Tekrar deneyebilirsin.') })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refresh])

  function reload() { setLoading(true); setRefresh((current) => current + 1) }

  async function confirm(id) {
    setBusyId(id)
    setError('')
    setMessage('')
    try {
      await confirmReservation(id)
      setMessage('Rezervasyon onaylandı.')
      setDiscoveryId(id)
    } catch (err) {
      setError(err instanceof TypeError ? 'Bağlantı kesildi. Onay gerçekleşmiş olabilir; güncel durumu kontrol et.' : err.message || 'Rezervasyon onaylanamadı.')
    } finally {
      setBusyId(null)
      reload()
    }
  }

  return <section className="search-section" aria-labelledby="reservations-title">
    <div className="section-header"><h2 id="reservations-title">Rezervasyonlarım</h2><button type="button" className="secondary" disabled={loading || busyId !== null} onClick={() => { setError(''); reload() }}>Yenile</button></div>
    <p className="hint">Bu rezervasyonlar simülasyondur.</p>
    {loading && <p role="status">Rezervasyonlar yükleniyor…</p>}
    {error && <p className="error" role="alert">{error}</p>}
    {message && <p className="message" role="status">{message}</p>}
    {!loading && data && (data.reservations.length === 0 ? <p>Henüz rezervasyonun bulunmuyor.</p> :
      <ul className="flight-list">{data.reservations.map((reservation) => <li className="reservation-item" key={reservation.id}>
        <div className="section-header"><strong>{reservation.originCity} → {reservation.destinationCity}</strong><span className={`reservation-status ${reservation.status}`}>{labels[reservation.status] || reservation.status}</span></div>
        <p>{reservation.airline} · {reservation.flightCode} · {reservation.departureDate}</p>
        {reservation.returnFlight && <p>Dönüş: {reservation.returnFlight.originCity} → {reservation.returnFlight.destinationCity} · {reservation.returnFlight.departureDate} · {reservation.returnFlight.airline} · {reservation.returnFlight.flightCode}<br />Uçuş: {new Intl.NumberFormat('tr-TR').format(reservation.returnFlight.price)} {reservation.currencyAssumption} · Ek bagaj: {new Intl.NumberFormat('tr-TR').format(reservation.returnFlight.baggageFee || 0)} {reservation.currencyAssumption} · Koltuk: {reservation.returnFlight.seatNumber || 'Seçilmedi'} ({new Intl.NumberFormat('tr-TR').format(reservation.returnFlight.seatFee || 0)} {reservation.currencyAssumption})</p>}
        <p>Rezervasyon no: {reservation.id}</p>
        {reservation.extraBaggageKg == null ? <><p>Uçuş fiyatı: {new Intl.NumberFormat('tr-TR').format(reservation.price)} {reservation.currencyAssumption}</p><p className="hint">Bu eski rezervasyonda bagaj bilgisi kaydedilmemiş.</p></> : <><p>Uçuş: {new Intl.NumberFormat('tr-TR').format(reservation.price)} {reservation.currencyAssumption} · Ek bagaj: {new Intl.NumberFormat('tr-TR').format(reservation.baggageFee)} {reservation.currencyAssumption} · <strong>Toplam: {new Intl.NumberFormat('tr-TR').format(reservation.totalPrice)} {reservation.currencyAssumption}</strong></p><p>Simülasyon bagaj hakkı: 7 kg kabin + 15 kg kayıtlı{reservation.extraBaggageKg > 0 ? ` + ${reservation.extraBaggageKg} kg ek kayıtlı` : ''}.</p></>}
        {reservation.seatFee != null && <p>Koltuk: {reservation.seatNumber || 'Seçilmedi'} · {new Intl.NumberFormat('tr-TR').format(reservation.seatFee)} {reservation.currencyAssumption}</p>}
        {reservation.passengerFirstName ? <div className="passenger-details"><p>Yolcu: {reservation.passengerFirstName} {reservation.passengerLastName}</p><p>Doğum tarihi: {reservation.passengerBirthDate}</p>{reservation.passengerGender && <p>Cinsiyet: {({ female: 'Kadın', male: 'Erkek', other: 'Diğer', prefer_not_to_say: 'Belirtmek istemiyorum' })[reservation.passengerGender]}</p>}<p>Telefon: {reservation.passengerPhone}</p><p>İletişim e-postası: {reservation.contactEmail}</p></div> : <p className="hint">Bu eski rezervasyonda yolcu bilgileri kaydedilmemiş.</p>}
        {reservation.status === 'pending' && <><p>Son geçerlilik: {time(reservation.expiresAt)} (İstanbul). Süre ve durum sunucu tarafından kontrol edilir.</p><button type="button" disabled={busyId !== null} onClick={() => confirm(reservation.id)}>{busyId === reservation.id ? 'Onaylanıyor…' : 'Rezervasyonu onayla'}</button></>}
        {reservation.status === 'confirmed' && reservation.confirmedAt && <p>Onay zamanı: {time(reservation.confirmedAt)} (İstanbul)</p>}
        {reservation.status === 'confirmed' && <button type="button" className="secondary" onClick={() => setDiscoveryId(discoveryId === reservation.id ? null : reservation.id)}>{discoveryId === reservation.id ? 'Önerileri gizle' : 'Rotaları keşfet'}</button>}
        {reservation.status === 'confirmed' && discoveryId === reservation.id && <DiscoveryRoutes key={reservation.id} reservationId={reservation.id} onChoose={onChooseRoute} />}
      </li>)}</ul>)}
  </section>
}
