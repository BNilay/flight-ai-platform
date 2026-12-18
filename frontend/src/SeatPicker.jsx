import { useEffect, useState } from 'react'
import { getFlightSeats } from './api'

export default function SeatPicker({ flight, selected, onChange }) {
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [refresh, setRefresh] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    getFlightSeats(flight.id, controller.signal).then(setData)
      .catch(() => { if (!controller.signal.aborted) setError('Koltuk planı alınamadı. Koltuk seçmeden devam edebilirsin.') })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [flight.id, refresh])
  const rows = data ? [...new Set(data.seats.map((seat) => Number(seat.number.slice(0, -1))))] : []
  return <section className="seat-picker" aria-label="Simülasyon koltuk planı">
    <h4>Koltuk seçimi (isteğe bağlı)</h4>
    <p className="hint">Bu plan ve ücretler simülasyondur. Koltuk yalnızca rezervasyon oluşturulduğunda 10 dakika tutulur.</p>
    <button type="button" className="text-button" onClick={() => onChange(null)}>Koltuk seçmiyorum</button>
    {loading && <p role="status">Koltuk planı yükleniyor…</p>}
    {error && <><p className="error" role="status">{error}</p><button type="button" className="secondary" onClick={() => { setLoading(true); setError(''); setRefresh((n) => n + 1) }}>Tekrar dene</button></>}
    {data && !loading && !error && <>
      <p>{data.cabinClass === 'Business' ? 'Business: koltuk seçimi bilete dahil.' : 'Economy: pencere 500, koridor 350, orta 250 INR.'}</p>
      <p className="hint">Dolu koltuklar seçilemez. Eş zamanlı seçimler rezervasyon sırasında kontrol edilir.</p>
      <div className="seat-map">{rows.map((row) => <div key={row} className="seat-row"><span className="seat-row-number">{row}</span>{data.seats.filter((seat) => Number(seat.number.slice(0, -1)) === row).map((seat) => <button type="button" key={seat.number} className={`seat ${selected?.number === seat.number ? 'seat-selected' : ''} ${seat.number.endsWith('D') ? 'aisle' : ''}`} disabled={seat.occupied} aria-pressed={selected?.number === seat.number} aria-label={`${seat.number}, ${seat.occupied ? 'dolu' : `${seat.fee} INR`}`} onClick={() => onChange(seat)}>{seat.number}</button>)}</div>)}</div>
      <p>{selected ? `Seçilen koltuk: ${selected.number} · ${selected.fee} INR` : 'Koltuk seçilmedi.'}</p>
      <button type="button" className="text-button" onClick={() => { onChange(null); setLoading(true); setError(''); setRefresh((n) => n + 1) }}>Müsaitliği yenile</button>
    </>}
  </section>
}
