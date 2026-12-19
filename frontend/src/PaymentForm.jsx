import { useEffect, useState } from 'react'
import { getCampaigns, payReservation } from './api'

export default function PaymentForm({ reservation, onPaid, onCancel }) {
  const [name, setName] = useState('')
  const [number, setNumber] = useState('')
  const [month, setMonth] = useState('')
  const [year, setYear] = useState('')
  const [code, setCode] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [campaigns, setCampaigns] = useState(null)
  const [campaignError, setCampaignError] = useState('')
  const [campaignId, setCampaignId] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    getCampaigns(reservation.id, controller.signal).then((data) => setCampaigns(data.campaigns))
      .catch(() => { if (!controller.signal.aborted) setCampaignError('Kampanyalar alınamadı. Kampanya seçmeden devam edebilirsin.') })
    return () => controller.abort()
  }, [reservation.id])
  const selected = campaigns?.find((campaign) => campaign.id === campaignId)

  async function submit(event) {
    event.preventDefault()
    if (busy) return
    const digits = number.replace(/\s/g, '')
    const scenario = digits === '1111111111111111' ? 'approved' : digits === '2222222222222222' ? 'declined' : null
    if (!scenario) { setError('Yalnızca aşağıda gösterilen test kartı numaralarını kullanabilirsin.'); return }
    const current = new Date()
    const expiryMonth = Number(month)
    const expiryYear = Number(year)
    if (!name.trim() || expiryMonth < 1 || expiryMonth > 12 || !/^\d{4}$/.test(year) || expiryYear * 12 + expiryMonth < current.getFullYear() * 12 + current.getMonth() + 1 || !/^\d{3}$/.test(code)) {
      setError('Kart adını, geçerli son kullanma tarihini ve üç haneli güvenlik kodunu gir.'); return
    }
    setError('')
    setBusy(true)
    try {
      const result = await payReservation(reservation.id, scenario, campaignId || null)
      onPaid(result)
    } catch (err) {
      setError(err.status === 401 ? 'Ödeme için yeniden giriş yapmalısın.' : err instanceof TypeError ? 'Bağlantı kesildi. Tekrar denemeden önce rezervasyonunun güncel durumunu kontrol et.' : err.message || 'Test ödemesi tamamlanamadı.')
    } finally {
      setCode('')
      setBusy(false)
    }
  }

  return <section className="payment-panel" aria-label="Test ödemesi">
    <h4>Ödeme simülasyonu</h4>
    <div className="price-summary payment-summary">
    <p>İndirimsiz tutar: {new Intl.NumberFormat('tr-TR').format(reservation.totalPrice)} {reservation.currencyAssumption}</p>
    {selected && <p>Kampanya indirimi: −{new Intl.NumberFormat('tr-TR').format(selected.discountAmount)} {reservation.currencyAssumption}</p>}
    <p><strong>Ödenecek tutar: {new Intl.NumberFormat('tr-TR').format(reservation.totalPrice - (selected?.discountAmount || 0))} {reservation.currencyAssumption}</strong></p>
    </div>
    {campaignError && <p className="error" role="status">{campaignError}</p>}
    {!campaignError && campaigns === null && <p>Kampanyalar kontrol ediliyor…</p>}
    {campaigns?.length === 0 && <p>Kampanyanız bulunmamaktadır.</p>}
    {campaigns?.length > 0 && <label>Kampanya seç<select value={campaignId} onChange={(e) => setCampaignId(e.target.value)}><option value="">Kampanya kullanma</option>{campaigns.map((campaign) => <option key={campaign.id} value={campaign.id} disabled={!campaign.available || !campaign.applicable}>{campaign.name} · %{campaign.percent}{!campaign.available ? ` · Tekrar kullanım: ${new Date(campaign.nextAvailableAt).toLocaleDateString('tr-TR')}` : !campaign.applicable ? ' · Uçuşa uygun değil' : ''}</option>)}</select></label>}
    <p className="hint">Gerçek ödeme alınmaz. Gerçek kart bilgilerini kullanma; yalnızca aşağıdaki test numaraları geçerlidir.</p>
    <p className="hint">Başarılı: 1111 1111 1111 1111 · Başarısız: 2222 2222 2222 2222</p>
    <form onSubmit={submit} autoComplete="off">
      <label>Kart üzerindeki ad<input required maxLength={100} value={name} onChange={(e) => setName(e.target.value)} autoComplete="off" /></label>
      <label>Test kartı numarası<input required inputMode="numeric" maxLength={19} placeholder="1111 1111 1111 1111" value={number} onChange={(e) => setNumber(e.target.value)} autoComplete="off" /></label>
      <div className="payment-fields">
        <label>Son kullanma ayı<input required inputMode="numeric" placeholder="AA" maxLength={2} value={month} onChange={(e) => setMonth(e.target.value.replace(/\D/g, ''))} /></label>
        <label>Son kullanma yılı<input required inputMode="numeric" placeholder="YYYY" maxLength={4} value={year} onChange={(e) => setYear(e.target.value.replace(/\D/g, ''))} /></label>
        <label>Güvenlik kodu<input required type="password" inputMode="numeric" placeholder="123" maxLength={3} value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, ''))} autoComplete="off" /></label>
      </div>
      {error && <p className="error" role="alert">{error}</p>}
      <div className="account"><button type="submit" disabled={busy}>{busy ? 'İşleniyor…' : 'Test ödemesini tamamla'}</button><button type="button" className="secondary" disabled={busy} onClick={onCancel}>Vazgeç</button></div>
    </form>
  </section>
}
