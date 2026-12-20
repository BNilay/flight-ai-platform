import { useEffect, useRef, useState } from 'react'
import { forgotPassword, getAdminAccess, getApiHealth, getCurrentUser, login, logout, register, resetPassword } from './api'
import FlightSearch from './FlightSearch'
import Reservations from './Reservations'
import Campaigns from './Campaigns'
import AdminOverview from './AdminOverview'
import Account from './Account'
import flightAiLogo from './assets/flightai-logo.png'
import './App.css'

const initialForm = { firstName: '', lastName: '', phone: '', email: '', password: '', isAdult: false }
const resetFragment = window.location.hash.startsWith('#reset-password?')
  ? new URLSearchParams(window.location.hash.slice('#reset-password?'.length)) : null
const resetLink = resetFragment ? { email: resetFragment.get('email'), token: resetFragment.get('token') } : null

function App() {
  const [status, setStatus] = useState('checking')
  const [sessionStatus, setSessionStatus] = useState('checking')
  const [user, setUser] = useState(null)
  const [adminAccess, setAdminAccess] = useState(null)
  const [view, setView] = useState('search')
  const [discoveryRoute, setDiscoveryRoute] = useState(null)
  const [mode, setMode] = useState(resetLink ? 'reset' : null)
  const [resetDetails, setResetDetails] = useState(resetLink)
  const [confirmPassword, setConfirmPassword] = useState('')
  const [form, setForm] = useState(initialForm)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [accountMenuOpen, setAccountMenuOpen] = useState(false)
  const accountMenu = useRef(null)
  const accountMenuButton = useRef(null)
  const userId = user?.id

  useEffect(() => {
    if (!accountMenuOpen) return
    function closeOutside(event) { if (!accountMenu.current?.contains(event.target)) setAccountMenuOpen(false) }
    function closeOnEscape(event) {
      if (event.key === 'Escape') { setAccountMenuOpen(false); accountMenuButton.current?.focus() }
    }
    document.addEventListener('pointerdown', closeOutside)
    document.addEventListener('keydown', closeOnEscape)
    return () => { document.removeEventListener('pointerdown', closeOutside); document.removeEventListener('keydown', closeOnEscape) }
  }, [accountMenuOpen])

  useEffect(() => {
    if (resetLink) window.history.replaceState(null, '', window.location.pathname + window.location.search)
    const controller = new AbortController()
    getApiHealth(controller.signal)
      .then((data) => setStatus(data.status === 'healthy' ? 'connected' : 'unavailable'))
      .catch((err) => { if (err.name !== 'AbortError') setStatus('unavailable') })
    getCurrentUser(controller.signal)
      .then((currentUser) => { setUser(currentUser); setSessionStatus('ready') })
      .catch((err) => { if (err.name !== 'AbortError') setSessionStatus('unavailable') })
    return () => controller.abort()
  }, [])

  useEffect(() => {
    if (!userId) return
    const controller = new AbortController()
    getAdminAccess(controller.signal).then((access) => { setAdminAccess(access); setView('admin') }).catch(() => { if (!controller.signal.aborted) setAdminAccess(null) })
    return () => controller.abort()
  }, [userId])

  useEffect(() => {
    function handleResetLink() {
      const prefix = '#reset-password?'
      if (!window.location.hash.startsWith(prefix)) return
      const params = new URLSearchParams(window.location.hash.slice(prefix.length))
      setResetDetails({ email: params.get('email'), token: params.get('token') })
      setForm(initialForm)
      setConfirmPassword('')
      setError('')
      setMessage('')
      setMode('reset')
      window.history.replaceState(null, '', window.location.pathname + window.location.search)
    }
    window.addEventListener('hashchange', handleResetLink)
    return () => window.removeEventListener('hashchange', handleResetLink)
  }, [])

  function changeMode(nextMode) {
    setMode(nextMode)
    setForm(initialForm)
    setResetDetails(null)
    setConfirmPassword('')
    setError('')
    setMessage('')
  }

  async function submit(event) {
    event.preventDefault()
    setBusy(true)
    setError('')
    setMessage('')
    try {
      if (mode === 'forgot') {
        await forgotPassword(form.email)
        setMessage('Hesap mevcutsa bağlantı hazırlanmıştır. Yerel test için API terminalini kontrol et.')
      } else if (mode === 'reset') {
        if (!resetDetails?.email || !resetDetails?.token) throw new Error('Bağlantı geçersiz. Lütfen yeni bir bağlantı iste.')
        if (form.password !== confirmPassword) throw new Error('Parolalar eşleşmiyor.')
        await resetPassword({ ...resetDetails, newPassword: form.password })
        setResetDetails(null)
        setConfirmPassword('')
        setForm(initialForm)
        setMode(user ? null : 'login')
        setMessage(user ? 'Parolan değiştirildi. Tekrar giriş yapmak için çıkış yapabilirsin.' : 'Parolan değiştirildi. Yeni parolanla giriş yapabilirsin.')
      } else if (mode === 'register') {
        await register(form)
        setForm(initialForm)
        setMode('login')
        setMessage('Hesabın oluşturuldu. Şimdi giriş yapabilirsin.')
      } else {
        await login({ email: form.email, password: form.password })
        setForm(initialForm)
        const currentUser = await getCurrentUser()
        if (!currentUser) throw new Error('Oturum bilgisi alınamadı. Lütfen tekrar deneyin.')
        setUser(currentUser)
        setSessionStatus('ready')
        setMode(null)
        setMessage('Giriş başarılı.')
      }
    } catch (err) {
      setError(err.status === 401 && mode === 'login' ? 'Giriş yapılamadı. Bilgilerini kontrol edip tekrar dene.' : err.message || 'API bağlantısı kurulamadı.')
    } finally { setBusy(false) }
  }

  async function signOut() {
    setBusy(true)
    setError('')
    setMessage('')
    try {
      await logout()
      setUser(null)
      setAdminAccess(null)
      setView('search')
      setDiscoveryRoute(null)
      setMessage('Çıkış yapıldı.')
    } catch (err) { setError(err.message || 'Çıkış yapılamadı.') }
    finally { setBusy(false) }
  }

  const statusText = { checking: 'Bağlantı kontrol ediliyor…', connected: 'API bağlantısı hazır', unavailable: 'API bağlantısı kurulamadı. API’nin çalıştığını kontrol edin.' }
  const fields = [
    ['firstName', 'Ad', 'text', 'given-name'], ['lastName', 'Soyad', 'text', 'family-name'],
    ['phone', 'Telefon', 'tel', 'tel'], ['email', 'E-posta', 'email', 'email'],
    ['password', 'Parola', 'password', mode === 'register' || mode === 'reset' ? 'new-password' : 'current-password'],
  ]
  return (
    <main className="page">
      <header className="header">
        <div className="header-inner">
        <button type="button" className="brand" aria-label="FlightAI ana sayfa" onClick={() => { setView('search'); setDiscoveryRoute(null); changeMode(null); window.scrollTo({ top: 0, behavior: 'smooth' }) }}><img src={flightAiLogo} alt="" /></button>
        {sessionStatus === 'checking' ? <span>Oturum kontrol ediliyor…</span> : user ? (
          <nav className="account" aria-label="Hesap ve uçuş arama">
            <button className="secondary" onClick={() => { setAccountMenuOpen(false); setView('search') }}>Uçuş ara</button>
            <div className="account-menu" ref={accountMenu}>
              <button type="button" className="account-menu-toggle" ref={accountMenuButton} aria-expanded={accountMenuOpen} aria-controls="account-menu-options" onClick={() => setAccountMenuOpen((open) => !open)}>Merhaba, {user.firstName} <span aria-hidden="true">▾</span></button>
              {accountMenuOpen && <div className="account-menu-options" id="account-menu-options">
                <button type="button" onClick={() => { setView('account'); setAccountMenuOpen(false) }}>Hesabım</button>
                <button type="button" onClick={() => { setView('reservations'); setAccountMenuOpen(false) }}>Rezervasyonlarım</button>
                <button type="button" onClick={() => { setView('campaigns'); setAccountMenuOpen(false) }}>Kampanyalarım</button>
                {adminAccess && <button type="button" onClick={() => { setView('admin'); setAccountMenuOpen(false) }}>Admin paneli</button>}
                <button type="button" disabled={busy} onClick={() => { setAccountMenuOpen(false); signOut() }}>Çıkış yap</button>
              </div>}
            </div>
          </nav>
        ) : sessionStatus === 'unavailable' ? <span>Oturum bilgisine ulaşılamadı.</span> : (
          <nav className="account" aria-label="Hesap"><button className="secondary" onClick={() => changeMode('login')}>Giriş yap</button><button onClick={() => changeMode('register')}>Kayıt ol</button></nav>
        )}
        </div>
      </header>
      {(view !== 'admin' || mode === 'reset') && <div className={`content ${mode && (!user || mode === 'reset') ? 'with-form' : ''}`}>
      <section className="card">
        <p className="eyebrow">Uçuş keşfine hoş geldiniz</p>
        <h1>Bir sonraki yolculuğunu keşfet.</h1>
        <p>Sana uygun uçuşları keşfet.</p>
        <p className="status" role="status">{statusText[status]}</p>
      </section>
      {mode && (!user || mode === 'reset') && (
        <section className="form-card" aria-labelledby="auth-title">
          <p className="auth-eyebrow">FLIGHTAI HESABI</p>
          <h2 id="auth-title">{({ register: 'Hesap oluştur', login: 'Giriş yap', forgot: 'Şifremi unuttum', reset: 'Yeni parola belirle' })[mode]}</h2>
          <p className="auth-description">{({ register: 'Bilgilerini girerek yolculuğunu planlamaya başla.', login: 'Rezervasyonlarına ve sana özel önerilere ulaş.', forgot: 'Hesabına kayıtlı e-posta adresini gir.', reset: 'Hesabın için yeni bir parola oluştur.' })[mode]}</p>
          {mode === 'forgot' && <p>Yerel testte bağlantı, hesap mevcutsa API terminalinde gösterilir.</p>}
          <form onSubmit={submit}>
            {fields.filter(([name]) => mode === 'register' || (mode === 'login' && (name === 'email' || name === 'password')) || (mode === 'forgot' && name === 'email') || (mode === 'reset' && name === 'password')).map(([name, label, type, autocomplete]) => (
              <label key={name}>{label}<input name={name} type={type} autoComplete={autocomplete} placeholder={name === 'phone' ? 'Örn. 0551 123 45 67' : undefined} required maxLength={name === 'firstName' || name === 'lastName' ? 100 : name === 'phone' ? 30 : name === 'email' ? 256 : undefined} value={form[name]} onChange={(event) => setForm({ ...form, [name]: event.target.value })} /></label>
            ))}
            {mode === 'reset' && <label>Yeni parolayı tekrar gir<input type="password" autoComplete="new-password" required value={confirmPassword} onChange={(event) => setConfirmPassword(event.target.value)} /></label>}
            {(mode === 'register' || mode === 'reset') && <p className="hint">Parola en az 8 karakter, bir büyük harf, bir küçük harf ve bir rakam içermelidir.</p>}
            {mode === 'register' && <label className="checkbox-label"><input type="checkbox" required checked={form.isAdult} onChange={(event) => setForm({ ...form, isAdult: event.target.checked })} />18 yaşında veya daha büyük olduğumu beyan ediyorum.</label>}
            {mode === 'login' && <button type="button" className="text-button" onClick={() => changeMode('forgot')}>Şifremi unuttum</button>}
            <button type="submit" className="auth-submit" disabled={busy}>{busy ? 'İşleniyor…' : ({ register: 'Kayıt ol', login: 'Giriş yap', forgot: 'Bağlantı oluştur', reset: 'Parolayı değiştir' })[mode]}</button>
            {mode === 'forgot' && <button type="button" className="text-button" onClick={() => changeMode('login')}>Girişe dön</button>}
          </form>
          {(mode === 'login' || mode === 'register') && <p className="auth-switch">{mode === 'login' ? 'Henüz hesabın yok mu?' : 'Zaten hesabın var mı?'} <button type="button" className="text-button" onClick={() => changeMode(mode === 'login' ? 'register' : 'login')}>{mode === 'login' ? 'Kayıt ol' : 'Giriş yap'}</button></p>}
          <p className="auth-home"><button type="button" className="text-button" onClick={() => { changeMode(null); setView('search') }}>Ana sayfaya dön</button></p>
        </section>
      )}
      </div>}
      {!(mode && (!user || mode === 'reset')) && (view === 'admin' && user ? <AdminOverview key={user.id} /> : view === 'account' && user ? <Account key={user.id} user={user} onUpdated={setUser} /> : view === 'reservations' && user ? <Reservations key={user.id} onChooseRoute={(route) => { setDiscoveryRoute(route); setView('search') }} /> : view === 'campaigns' && user ? <Campaigns key={user.id} /> : <FlightSearch key={user?.id || 'guest'} isLoggedIn={Boolean(user)} user={user} initialRoute={discoveryRoute} />)}
      {message && <p className="message" role="status">{message}</p>}
      {error && <p className="error" role="alert">{error}</p>}
      <p className="notice">Bu uygulamadaki uçuşlar ve rezervasyonlar simülasyondur.</p>
    </main>
  )
}
export default App
