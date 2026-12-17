import { useEffect, useState } from 'react'
import { getDiscoveryRoutes } from './api'

export default function DiscoveryRoutes({ reservationId, onChoose }) {
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [retry, setRetry] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    getDiscoveryRoutes(reservationId, controller.signal)
      .then((result) => setData(result))
      .catch((err) => { if (!controller.signal.aborted) setError(err.status === 401 ? 'Önerileri görmek için yeniden giriş yap.' : 'Keşif önerileri şu anda alınamıyor.') })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [reservationId, retry])

  return <section className="discovery" aria-label="Keşfedebileceğin rotalar">
    <h3>Keşfedebileceğin rotalar</h3>
    {loading && <p role="status">Öneriler hazırlanıyor…</p>}
    {error && <><p className="error" role="status">{error}</p><button type="button" className="secondary" onClick={() => { setError(''); setLoading(true); setRetry((value) => value + 1) }}>Tekrar dene</button></>}
    {!loading && !error && data && <>
      {data.recommendations.length === 0 ? <p>Şu anda önerilecek rota bulunamadı.</p> : <><p>Bir rota seçip tarihini belirleyebilirsin.</p><div className="route-list">{data.recommendations.map((route) => <button type="button" className="secondary" key={`${route.origin}-${route.destination}`} onClick={() => onChoose(route)}>{route.origin} → {route.destination}</button>)}</div></>}
      <p className="hint">Öneriler, seçtiğin tarihte uçuş bulunduğunu garanti etmez.</p>
    </>}
  </section>
}
