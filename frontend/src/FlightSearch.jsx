import { useEffect, useRef, useState } from 'react'
import { createReservation, getRouteRecommendations, searchFlights } from './api'
import DiscoveryRoutes from './DiscoveryRoutes'
import SeatPicker from './SeatPicker'
import PaymentForm from './PaymentForm'
import mumbaiImage from './assets/mumbai.jpg'
import delhiImage from './assets/delhi.jpg'
import bangaloreImage from './assets/bangalore.jpg'
import ahmedabadImage from './assets/ahmedabad.jpg'
import bhubaneswarImage from './assets/bhubaneswar.jpg'
import chennaiImage from './assets/chennai.jpg'
import goaImage from './assets/goa.jpg'
import guwahatiImage from './assets/guwahati.jpg'
import hyderabadImage from './assets/hyderabad.jpg'
import jaipurImage from './assets/jaipur.jpg'
import kochiImage from './assets/kochi.jpg'
import kolkataImage from './assets/kolkata.jpg'
import lucknowImage from './assets/lucknow.jpg'
import puneImage from './assets/pune.jpg'
import srinagarImage from './assets/srinagar.jpg'

const cities = ['Ahmedabad', 'Bangalore', 'Bhubaneswar', 'Chennai', 'Delhi', 'Goa', 'Guwahati', 'Hyderabad', 'Jaipur', 'Kochi', 'Kolkata', 'Lucknow', 'Mumbai', 'Pune', 'Srinagar']
const destinationImages = { Ahmedabad: ahmedabadImage, Bangalore: bangaloreImage, Bhubaneswar: bhubaneswarImage,
  Chennai: chennaiImage, Delhi: delhiImage, Goa: goaImage, Guwahati: guwahatiImage, Hyderabad: hyderabadImage,
  Jaipur: jaipurImage, Kochi: kochiImage, Kolkata: kolkataImage, Lucknow: lucknowImage, Mumbai: mumbaiImage,
  Pune: puneImage, Srinagar: srinagarImage }
const times = { Early_Morning: 'Sabah erken', Morning: 'Sabah', Afternoon: 'Öğleden sonra', Evening: 'Akşam', Night: 'Gece', Late_Night: 'Gece geç' }
const stops = { zero: 'Direkt', one: '1 aktarma', two_or_more: '2 veya daha fazla aktarma' }
const cabinClasses = { Economy: 'Ekonomi', Business: 'Business' }
const baggageFees = { 0: 0, 5: 2500, 10: 5000 }
const money = (value) => new Intl.NumberFormat('tr-TR').format(value)

function formatDuration(hours) {
  const minutes = Math.round(hours * 60)
  const wholeHours = Math.floor(minutes / 60)
  const remainingMinutes = minutes % 60
  return [wholeHours ? `${wholeHours} saat` : '', remainingMinutes ? `${remainingMinutes} dakika` : ''].filter(Boolean).join(' ') || '0 dakika'
}

function istanbulDate(offset) {
  const parts = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Istanbul', year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date())
  const value = Object.fromEntries(parts.map(({ type, value }) => [type, value]))
  const date = new Date(Date.UTC(Number(value.year), Number(value.month) - 1, Number(value.day) + offset))
  return date.toISOString().slice(0, 10)
}

export default function FlightSearch({ isLoggedIn, user, initialRoute }) {
  const [form, setForm] = useState({ origin: initialRoute?.origin || '', destination: initialRoute?.destination || '', date: '' })
  const [tripType, setTripType] = useState('oneway')
  const [returnDate, setReturnDate] = useState('')
  const [itinerary, setItinerary] = useState(null)
  const [outboundFlight, setOutboundFlight] = useState(null)
  const [returnFlight, setReturnFlight] = useState(null)
  const [returnBaggageKg, setReturnBaggageKg] = useState(0)
  const [returnSeat, setReturnSeat] = useState(null)
  const [submitted, setSubmitted] = useState(null)
  const [result, setResult] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const [recommendations, setRecommendations] = useState(null)
  const [recommendationError, setRecommendationError] = useState('')
  const [recommendationsLoading, setRecommendationsLoading] = useState(isLoggedIn)
  const [retryCount, setRetryCount] = useState(0)
  const [selectedFlight, setSelectedFlight] = useState(null)
  const [passenger, setPassenger] = useState({ passengerFirstName: '', passengerLastName: '', passengerBirthDate: '', passengerGender: '', passengerPhone: user?.phone || '', contactEmail: user?.email || '' })
  const [extraBaggageKg, setExtraBaggageKg] = useState(0)
  const [selectedSeat, setSelectedSeat] = useState(null)
  const [reservation, setReservation] = useState(null)
  const [reservationError, setReservationError] = useState('')
  const [reserving, setReserving] = useState(false)
  const [showPayment, setShowPayment] = useState(false)
  const [clock, setClock] = useState(null)
  const activeRequest = useRef(null)
  const dateInput = useRef(null)
  const reservationPanel = useRef(null)
  useEffect(() => () => activeRequest.current?.abort(), [])
  useEffect(() => { if (reservation) reservationPanel.current?.scrollIntoView({ behavior: 'smooth', block: 'center' }) }, [reservation])
  useEffect(() => {
    if (!reservation || reservation.status !== 'pending') return
    const timer = window.setInterval(() => setClock(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [reservation])

  useEffect(() => {
    if (!isLoggedIn) return
    const controller = new AbortController()
    getRouteRecommendations(controller.signal)
      .then((data) => { setRecommendations(data); setRecommendationError('') })
      .catch((err) => {
        if (!controller.signal.aborted) setRecommendationError(err.status === 401 ? 'Önerileri görmek için yeniden giriş yap.' : 'Rota önerileri şu anda alınamıyor. Daha sonra tekrar deneyebilirsin.')
      })
      .finally(() => { if (!controller.signal.aborted) setRecommendationsLoading(false) })
    return () => controller.abort()
  }, [isLoggedIn, retryCount])

  function chooseRoute(route) {
    activeRequest.current?.abort()
    setLoading(false)
    setForm((current) => ({ ...current, origin: route.origin, destination: route.destination }))
    setResult(null)
    setSelectedFlight(null)
    setItinerary(null)
    setOutboundFlight(null)
    setReturnFlight(null)
    setError('')
    dateInput.current?.focus()
  }

  async function loadFlights(search, page = 1) {
    activeRequest.current?.abort()
    const controller = new AbortController()
    activeRequest.current = controller
    setLoading(true)
    setError('')
    setResult(null)
    try {
      const data = await searchFlights({ ...search, page }, controller.signal)
      if (!controller.signal.aborted) { setResult(data); setSubmitted(search) }
    } catch (err) {
      if (!controller.signal.aborted) setError(err.status === 401 ? 'Kişiselleştirilmiş sıralama için giriş yapmalısın.' : err instanceof TypeError ? 'API bağlantısı kurulamadı. Lütfen tekrar deneyin.' : err.message || 'Uçuşlar alınamadı. Lütfen tekrar deneyin.')
    } finally {
      if (!controller.signal.aborted) setLoading(false)
    }
  }

  function submit(event) {
    event.preventDefault()
    setResult(null)
    setSelectedFlight(null)
    setOutboundFlight(null)
    setReturnFlight(null)
    setItinerary(null)
    if (form.origin === form.destination) { setError('Kalkış ve varış şehirleri farklı olmalıdır.'); return }
    if (form.date < istanbulDate(1) || form.date > istanbulDate(49)) { setError('Yarından başlayarak 49 gün içinde bir tarih seçin.'); return }
    if (tripType === 'roundtrip' && (!returnDate || returnDate < form.date || returnDate > istanbulDate(49))) { setError('Dönüş tarihi gidiş tarihiyle aynı veya daha sonra olmalıdır.'); return }
    setItinerary({ ...form, tripType, returnDate })
    loadFlights({ ...form, sort: isLoggedIn ? 'personalized' : 'price' })
  }

  function selectFlight(flight) {
    setReservationError('')
    if (itinerary?.tripType === 'roundtrip' && !outboundFlight) {
      setOutboundFlight(flight)
      setSelectedFlight(null)
      setReturnFlight(null)
      loadFlights({ origin: itinerary.destination, destination: itinerary.origin, date: itinerary.returnDate, sort: submitted?.sort || (isLoggedIn ? 'personalized' : 'price') })
      return
    }
    setSelectedFlight(outboundFlight || flight)
    setReturnFlight(outboundFlight ? flight : null)
    setExtraBaggageKg(0)
    setSelectedSeat(null)
    setReturnBaggageKg(0)
    setReturnSeat(null)
  }

  async function reserve(event) {
    event.preventDefault()
    if (!selectedFlight || reserving) return
    setReserving(true)
    setReservationError('')
    try {
      const back = returnFlight && { demoFlightId: returnFlight.id, displayedPrice: returnFlight.price, extraBaggageKg: returnBaggageKg, displayedBaggageFee: baggageFees[returnBaggageKg], seatNumber: returnSeat?.number || null, displayedSeatFee: returnSeat?.fee || 0 }
      const created = await createReservation(selectedFlight, passenger, { extraBaggageKg, displayedBaggageFee: baggageFees[extraBaggageKg] }, { seatNumber: selectedSeat?.number || null, displayedSeatFee: selectedSeat?.fee || 0 }, back)
      setClock(Date.now())
      setShowPayment(false)
      setReservation(created)
      setSelectedFlight(null)
      setResult(null)
    } catch (err) {
      setReservationError(err.status === 401 ? 'Rezervasyon için yeniden giriş yapmalısın.' : err instanceof TypeError ? 'Bağlantı kesildi. Rezervasyon oluşmuş olabilir; tekrar denemeden önce rezervasyonlarını kontrol et.' : err.message || 'Rezervasyon oluşturulamadı.')
    } finally { setReserving(false) }
  }

  return (
    <section className="search-section" aria-labelledby="search-title">
      <h2 id="search-title">Uçuş ara</h2>
      <form className="search-form" onSubmit={submit}>
        <label>Yolculuk türü<select value={tripType} onChange={(e) => setTripType(e.target.value)}><option value="oneway">Tek yön</option><option value="roundtrip">Gidiş-dönüş</option></select></label>
        <label>Kalkış şehri<select required value={form.origin} onChange={(e) => setForm({ ...form, origin: e.target.value })}>
          <option value="">Şehir seçin</option>{cities.map(city => <option key={city}>{city}</option>)}
        </select></label>
        <label>Varış şehri<select required value={form.destination} onChange={(e) => setForm({ ...form, destination: e.target.value })}>
          <option value="">Şehir seçin</option>{cities.map(city => <option key={city}>{city}</option>)}
        </select></label>
        <label>Uçuş tarihi<input ref={dateInput} required type="date" min={istanbulDate(1)} max={istanbulDate(49)} value={form.date} onChange={(e) => setForm({ ...form, date: e.target.value })} /></label>
        {tripType === 'roundtrip' && <label>Dönüş tarihi<input required type="date" min={form.date || istanbulDate(1)} max={istanbulDate(49)} value={returnDate} onChange={(e) => setReturnDate(e.target.value)} /></label>}
        <button type="submit" disabled={loading}>{loading ? 'Aranıyor…' : 'Uçuş ara'}</button>
      </form>
      <p className="hint">Yarından başlayarak 49 gün içindeki uçuşları arayabilirsin.</p>
      {isLoggedIn && <div className="recommendations" aria-labelledby="recommendations-title">
        <p className="recommendations-eyebrow">YENİ YERLER KEŞFET</p>
        <h3 id="recommendations-title">Sana önerilen rotalar</h3>
        {recommendationsLoading && <p role="status">Öneriler hazırlanıyor…</p>}
        {recommendationError && <><p className="error" role="status">{recommendationError}</p><button type="button" className="secondary" onClick={() => { setRecommendationError(''); setRecommendationsLoading(true); setRetryCount((count) => count + 1) }}>Tekrar dene</button></>}
        {recommendations && !recommendationsLoading && <>
          <p className="hint">{recommendations.method === 'popular_routes' ? 'Keşfedebileceğin popüler rotalar.' : 'Geçmişine göre keşfedebileceğin rotalar.'} Bir rota seçip tarihini belirleyebilirsin.</p>
          {recommendations.recommendations.length === 0 ? <p>Şu anda önerilecek rota bulunamadı.</p> : <div className="route-list">{recommendations.recommendations.map((route) => <button type="button" className="secondary route-card" key={`${route.origin}-${route.destination}`} onClick={() => chooseRoute(route)}>{destinationImages[route.destination] && <img className="route-card-image" src={destinationImages[route.destination]} alt="" />}<span className="route-card-content"><span className="route-card-label">ROTAYI KEŞFET <span aria-hidden="true">↗</span></span><span className="route-card-cities"><span>{route.origin}</span><span aria-hidden="true">→</span><span>{route.destination}</span></span></span></button>)}</div>}
          <p className="hint">Öneriler, seçtiğin tarihte uçuş bulunduğunu garanti etmez.</p>
        </>}
      </div>}
      {error && <p className="error" role="alert">{error}</p>}
      {loading && <p role="status">Uçuşlar aranıyor…</p>}
      {reservation && <section ref={reservationPanel} className="reservation-panel" aria-live="polite">
        <h3>{reservation.status === 'confirmed' ? 'Rezervasyon onaylandı' : 'Bekleyen rezervasyon oluşturuldu'}</h3>
        <p>Rezervasyon numarası: {reservation.id} · {reservation.originCity} → {reservation.destinationCity}</p>
        {reservation.discountAmount > 0 && <p>Kampanya indirimi: −{money(reservation.discountAmount)} {reservation.currencyAssumption}</p>}
        {reservation.returnFlight && <p>Dönüş: {reservation.returnFlight.originCity} → {reservation.returnFlight.destinationCity} · {reservation.returnFlight.departureDate} · Uçuş: {money(reservation.returnFlight.price)} INR · Ek bagaj: {money(reservation.returnFlight.baggageFee)} INR · Koltuk: {reservation.returnFlight.seatNumber || 'Seçilmedi'} ({money(reservation.returnFlight.seatFee)} INR)</p>}
        <p>Uçuş: {money(reservation.price)} {reservation.currencyAssumption} · Ek bagaj: {money(reservation.baggageFee)} {reservation.currencyAssumption} · Koltuk: {money(reservation.seatFee)} {reservation.currencyAssumption} · <strong>Toplam: {money(reservation.totalPrice)} {reservation.currencyAssumption}</strong></p>
        <p>Koltuk: {reservation.seatNumber || 'Seçilmedi'}</p>
        <p>Simülasyon bagaj hakkı: 7 kg kabin + 15 kg kayıtlı bagaj{reservation.extraBaggageKg > 0 ? ` + ${reservation.extraBaggageKg} kg ek kayıtlı bagaj` : ''}.</p>
        {reservation.status === 'pending' && <p>Son geçerlilik: {new Date(reservation.expiresAt).toLocaleString('tr-TR', { timeZone: 'Europe/Istanbul' })} (İstanbul)</p>}
        {reservation.status === 'pending' ? <>
          <p>Durum: Bekliyor. Rezervasyon henüz onaylanmadı.</p>
          {clock !== null && clock >= new Date(reservation.expiresAt).getTime() && <p className="error">Süre dolmuş görünüyor. Kesin durum sunucu tarafından kontrol edilir.</p>}
          {showPayment ? <PaymentForm reservation={reservation} onCancel={() => setShowPayment(false)} onPaid={(confirmed) => { setReservation((current) => ({ ...current, ...confirmed })); setShowPayment(false) }} /> : <button type="button" onClick={() => setShowPayment(true)}>Ödemeye geç</button>}
        </> : <><p>Durum: Onaylandı. Bu bir simülasyon rezervasyonudur.</p><DiscoveryRoutes key={reservation.id} reservationId={reservation.id} onChoose={chooseRoute} /></>}
      </section>}
      {result && <div className="results" aria-live="polite">
        {itinerary?.tripType === 'roundtrip' && <h3>{outboundFlight ? 'Dönüş uçuşunu seç' : 'Gidiş uçuşunu seç'}</h3>}
        {outboundFlight && <><p>Seçilen gidiş: {outboundFlight.origin} → {outboundFlight.destination} · {outboundFlight.date} · {outboundFlight.flightCode}</p><button type="button" className="secondary" onClick={() => { setOutboundFlight(null); setReturnFlight(null); setSelectedFlight(null); loadFlights({ origin: itinerary.origin, destination: itinerary.destination, date: itinerary.date, sort: submitted?.sort || (isLoggedIn ? 'personalized' : 'price') }) }}>Gidiş seçimini değiştir</button></>}
        <h3>{submitted.origin} → {submitted.destination} · {submitted.date}</h3>
        {result.total === 0 ? <p>Bu tarih ve rota için uçuş bulunamadı.</p> : <>
          <p>{result.total} uçuş bulundu. Fiyatlar {result.currencyAssumption} cinsindendir.</p>
          {!selectedFlight && <label className="sort-control">Sıralama
            <select value={result.sort} onChange={(event) => loadFlights({ ...submitted, sort: event.target.value })}>
              <option value="price">En ucuz</option>
              <option value="duration">En kısa</option>
              <option value="personalized" disabled={!isLoggedIn}>Sana özel{isLoggedIn ? '' : ' (giriş gerekli)'}</option>
            </select>
          </label>}
          {result.ordering === 'price_fallback' && <p className="hint">Henüz yeterli geçmişin olmadığı için uçuşlar fiyata göre sıralandı.</p>}
          <ul className="flight-list">{result.flights.filter(flight => !selectedFlight || flight.id === (returnFlight?.id || selectedFlight.id)).map(flight => <li key={flight.id} className="flight-card">
            <div className="flight-details">
              <p className="flight-airline"><strong>{flight.airline.replaceAll('_', ' ')}</strong><span>{flight.flightCode}</span></p>
              <div className="flight-route">
                <div><span className="flight-label">Kalkış</span><strong>{flight.origin}</strong><span>{times[flight.departure] || flight.departure}</span></div>
                <div className="flight-route-line" aria-hidden="true">→</div>
                <div><span className="flight-label">Varış</span><strong>{flight.destination}</strong><span>{times[flight.arrival] || flight.arrival}</span></div>
              </div>
              <p className="flight-features"><span>{formatDuration(flight.durationHours)}</span><span>{stops[flight.stops] || flight.stops}</span><span>{cabinClasses[flight.cabinClass] || flight.cabinClass}</span></p>
            </div>
            <div className="flight-action"><span className="flight-label">Bilet fiyatı</span><strong>{new Intl.NumberFormat('tr-TR').format(flight.price)} {result.currencyAssumption}</strong>
              {!selectedFlight && <button type="button" disabled={!isLoggedIn || reserving} onClick={() => selectFlight(flight)}>{isLoggedIn ? 'Uçuşu seç' : 'Giriş gerekli'}</button>}
            </div>
            {selectedFlight && (returnFlight?.id || selectedFlight.id) === flight.id && <section className="reservation-panel selected-panel" aria-labelledby="selection-title">
              <h3 id="selection-title">Seçilen uçuş</h3>
              <p>{selectedFlight.origin} → {selectedFlight.destination} · {selectedFlight.date}</p>
              <p>{selectedFlight.airline} · {selectedFlight.flightCode} · {new Intl.NumberFormat('tr-TR').format(selectedFlight.price)} INR</p>
              {returnFlight && <p>Dönüş: {returnFlight.origin} → {returnFlight.destination} · {returnFlight.date} · {returnFlight.airline} · {returnFlight.flightCode} · {money(returnFlight.price)} INR</p>}
              <p>Bu işlem simülasyon için 10 dakika geçerli bekleyen bir rezervasyon oluşturur.</p>
              <form className="booking-form" onSubmit={reserve}>
                <div className="booking-section">
                <h4>Yolcu bilgileri</h4>
                <div className="booking-fields">
                <label>Ad<input required maxLength={100} value={passenger.passengerFirstName} onChange={(e) => setPassenger({ ...passenger, passengerFirstName: e.target.value })} /></label>
                <label>Soyad<input required maxLength={100} value={passenger.passengerLastName} onChange={(e) => setPassenger({ ...passenger, passengerLastName: e.target.value })} /></label>
                <label>Doğum tarihi<input type="date" required min="1900-01-01" max={istanbulDate(0)} value={passenger.passengerBirthDate} onChange={(e) => setPassenger({ ...passenger, passengerBirthDate: e.target.value })} /></label>
                <label>Cinsiyet (isteğe bağlı)<select value={passenger.passengerGender} onChange={(e) => setPassenger({ ...passenger, passengerGender: e.target.value })}><option value="">Seçiniz</option><option value="female">Kadın</option><option value="male">Erkek</option><option value="other">Diğer</option><option value="prefer_not_to_say">Belirtmek istemiyorum</option></select></label>
                <label>Yolcu cep telefonu<input type="tel" required maxLength={30} placeholder="Örn. 0551 123 45 67" value={passenger.passengerPhone} onChange={(e) => setPassenger({ ...passenger, passengerPhone: e.target.value })} /></label>
                </div>
                </div>
                <div className="booking-section">
                <h4>İletişim bilgileri</h4>
                <label>E-posta<input type="email" required maxLength={256} value={passenger.contactEmail} onChange={(e) => setPassenger({ ...passenger, contactEmail: e.target.value })} /></label>
                </div>
                <div className="booking-section">
                <h4>{returnFlight ? 'Gidiş bagaj ve koltuk seçimi' : 'Bagaj seçimi'}</h4>
                <p className="hint">Simülasyonda bilet fiyatına 7 kg kabin ve 15 kg kayıtlı bagaj dahildir.</p>
                <label>Ek kayıtlı bagaj<select value={extraBaggageKg} onChange={(e) => setExtraBaggageKg(Number(e.target.value))}>
                  <option value={0}>Ek bagaj istemiyorum · 0 INR</option>
                  <option value={5}>+5 kg · 2.500 INR</option>
                  <option value={10}>+10 kg · 5.000 INR</option>
                </select></label>
                <SeatPicker key={selectedFlight.id} flight={selectedFlight} selected={selectedSeat} onChange={setSelectedSeat} />
                </div>
                {returnFlight && <div className="booking-section"><h4>Dönüş bagaj ve koltuk seçimi</h4><label>Dönüş için ek kayıtlı bagaj<select value={returnBaggageKg} onChange={(e) => setReturnBaggageKg(Number(e.target.value))}><option value={0}>Ek bagaj istemiyorum · 0 INR</option><option value={5}>+5 kg · 2.500 INR</option><option value={10}>+10 kg · 5.000 INR</option></select></label><SeatPicker key={returnFlight.id} flight={returnFlight} selected={returnSeat} onChange={setReturnSeat} /></div>}
                <div className="price-summary">
                <h4>Fiyat özeti</h4>
                <p>Gidiş: {money(selectedFlight.price)} INR · Ek bagaj: {money(baggageFees[extraBaggageKg])} INR · Koltuk: {money(selectedSeat?.fee || 0)} INR</p>
                {returnFlight && <p>Dönüş: {money(returnFlight.price)} INR · Ek bagaj: {money(baggageFees[returnBaggageKg])} INR · Koltuk: {money(returnSeat?.fee || 0)} INR</p>}
                <p><strong>Toplam: {money(selectedFlight.price + baggageFees[extraBaggageKg] + (selectedSeat?.fee || 0) + (returnFlight?.price || 0) + (returnFlight ? baggageFees[returnBaggageKg] + (returnSeat?.fee || 0) : 0))} INR</strong></p>
                <p className="hint">Bagaj hakları ve ücretleri simülasyon için belirlenmiştir.</p>
                </div>
                {reservationError && <p className="error" role="alert">{reservationError}</p>}
                <div className="account"><button type="submit" disabled={reserving}>{reserving ? 'Oluşturuluyor…' : 'Rezervasyon oluştur'}</button><button type="button" className="secondary" disabled={reserving} onClick={() => setSelectedFlight(null)}>Vazgeç</button></div>
              </form>
            </section>}
          </li>)}</ul>
          {!selectedFlight && result.totalPages > 1 && <nav className="pagination" aria-label="Uçuş sonuçları sayfaları">
            <button type="button" className="secondary" disabled={result.page <= 1} onClick={() => loadFlights(submitted, result.page - 1)}>Önceki</button>
            <span>Sayfa {result.page} / {result.totalPages}</span>
            <button type="button" className="secondary" disabled={result.page >= result.totalPages} onClick={() => loadFlights(submitted, result.page + 1)}>Sonraki</button>
          </nav>}
        </>}
      </div>}
    </section>
  )
}
