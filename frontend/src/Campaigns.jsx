import { useEffect, useState } from 'react'
import { getCampaigns } from './api'

export default function Campaigns() {
  const [campaigns, setCampaigns] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    getCampaigns(null, controller.signal).then((data) => setCampaigns(data.campaigns))
      .catch(() => { if (!controller.signal.aborted) setError('Kampanyalar alınamadı. Lütfen tekrar dene.') })
    return () => controller.abort()
  }, [])
  return <section className="search-section"><h2>Kampanyalarım</h2>
    <p className="hint">Kampanyalar simülasyondur; satın alma geçmişinden hesaplanan K-Means segmentine göre gösterilir.</p>
    {error && <p className="error" role="alert">{error}</p>}
    {!error && campaigns === null && <p>Kampanyalar yükleniyor…</p>}
    {campaigns?.length === 0 && <p>Kampanyanız bulunmamaktadır.</p>}
    {campaigns?.map((campaign) => <div className="reservation-panel" key={campaign.id}><strong>{campaign.name} · %{campaign.percent}</strong><p>{campaign.available ? 'Ödeme sırasında uygun uçuşlarda kullanabilirsin.' : `Tekrar kullanım: ${new Date(campaign.nextAvailableAt).toLocaleDateString('tr-TR')}`}</p><p className="hint">Kampanya başarıyla kullanıldıktan 30 gün sonra yeniden kullanılabilir.</p></div>)}
  </section>
}
