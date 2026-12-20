import { useState } from 'react'
import { updateProfile } from './api'

export default function Account({ user, onUpdated }) {
  const [form, setForm] = useState({ firstName: user.firstName, lastName: user.lastName, phone: user.phone || '' })
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  async function submit(event) {
    event.preventDefault()
    if (busy) return
    setBusy(true); setError(''); setMessage('')
    try {
      const updated = await updateProfile(form)
      setForm({ firstName: updated.firstName, lastName: updated.lastName, phone: updated.phone || '' })
      onUpdated(updated)
      setMessage('Hesap bilgilerin güncellendi.')
    } catch (err) {
      setError(err.status === 401 ? 'Bilgilerini güncellemek için yeniden giriş yapmalısın.' : err.message || 'Bilgilerin kaydedilemedi.')
    } finally { setBusy(false) }
  }

  return <section className="search-section account-profile" aria-labelledby="account-title">
    <p className="auth-eyebrow">FLIGHTAI HESABI</p>
    <h2 id="account-title">Hesabım</h2>
    <p>Hesap bilgilerini burada görüntüleyip güncelleyebilirsin.</p>
    <form onSubmit={submit}>
      <label>Ad<input required maxLength={100} autoComplete="given-name" value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} /></label>
      <label>Soyad<input required maxLength={100} autoComplete="family-name" value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} /></label>
      <label>Telefon<input type="tel" required maxLength={30} autoComplete="tel" placeholder="Örn. 0551 123 45 67" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} /></label>
      <label>E-posta<input type="email" value={user.email || ''} readOnly /></label>
      <p className="hint">E-posta adresi şu anda değiştirilemez.</p>
      {error && <p className="error" role="alert">{error}</p>}
      {message && <p className="message" role="status">{message}</p>}
      <button type="submit" disabled={busy}>{busy ? 'Kaydediliyor…' : 'Değişiklikleri kaydet'}</button>
    </form>
  </section>
}
