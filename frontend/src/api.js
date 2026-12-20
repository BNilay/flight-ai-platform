// Relative URLs use the Vite proxy during local development.
export async function getApiHealth(signal) {
  const response = await fetch('/health', { signal, credentials: 'same-origin' })
  if (!response.ok) throw new Error('API bağlantısı kurulamadı.')
  return response.json()
}

async function request(path, options = {}) {
  const response = await fetch(path, { credentials: 'same-origin', ...options })
  const data = await response.json().catch(() => ({}))
  if (!response.ok) {
    const error = new Error(data.error || Object.values(data.errors || {}).flat().join(' ') || 'İşlem tamamlanamadı. Lütfen tekrar deneyin.')
    error.status = response.status
    throw error
  }
  return data
}

export async function getCurrentUser(signal) {
  try {
    return await request('/api/auth/me', { signal })
  } catch (error) {
    if (error.status === 401) return null
    throw error
  }
}

async function authPost(action, body) {
  const { token } = await request('/api/auth/csrf')
  return request(`/api/auth/${action}`, {
    method: 'POST',
    headers: { 'X-CSRF-TOKEN': token, ...(body ? { 'Content-Type': 'application/json' } : {}) },
    ...(body ? { body: JSON.stringify(body) } : {}),
  })
}

export const register = (details) => authPost('register', details)
export const login = (details) => authPost('login', details)
export const logout = () => authPost('logout')
export const forgotPassword = (email) => authPost('forgot-password', { email })
export const resetPassword = (details) => authPost('reset-password', details)
export async function updateProfile(details) {
  const { token } = await request('/api/auth/csrf')
  return request('/api/auth/me', { method: 'PUT', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token }, body: JSON.stringify(details) })
}
export const getRouteRecommendations = (signal) => request('/api/recommendations/routes', { signal })
export const getReservations = (signal) => request('/api/reservations', { signal })
export const getDiscoveryRoutes = (id, signal) => request(`/api/reservations/${id}/discovery`, { signal })
export const getFlightSeats = (id, signal) => request(`/api/flights/${id}/seats`, { signal })
export const getAdminAccess = (signal) => request('/api/admin/access', { signal })
export const getAdminOverview = (signal) => request('/api/admin/overview', { signal })
export const getAdminCampaigns = (signal) => request('/api/admin/campaigns/', { signal })
export async function saveAdminCampaign(campaign, id) {
  const { token } = await request('/api/auth/csrf')
  return request(`/api/admin/campaigns/${id || ''}`, {
    method: id ? 'PUT' : 'POST',
    headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
    body: JSON.stringify(campaign),
  })
}
export function getAdminReservations(filters, signal) {
  const query = new URLSearchParams(Object.entries(filters).filter(([, value]) => value !== '' && value != null))
  return request(`/api/admin/reservations?${query}`, { signal })
}
export const getCampaigns = (id, signal) => request(`/api/campaigns${id ? `?reservationId=${id}` : ''}`, { signal })
export async function createReservation(flight, passenger, baggage, seat, returnFlight = null) {
  if (returnFlight) {
    let capabilities
    try {
      capabilities = await request('/api/reservations/capabilities')
    } catch (error) {
      if (error.status === 404) throw new Error('Bu sunucu gidiş-dönüş rezervasyonunu desteklemiyor. Lütfen test adresini kullanın.')
      throw error
    }
    if (!capabilities.roundTrip) throw new Error('Bu sunucu gidiş-dönüş rezervasyonunu desteklemiyor. Lütfen test adresini kullanın.')
  }
  const { token } = await request('/api/auth/csrf')
  return request('/api/reservations', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
    body: JSON.stringify({ demoFlightId: flight.id, displayedPrice: flight.price, ...baggage, ...seat, ...passenger, passengerGender: passenger.passengerGender || null, returnFlight }),
  })
}
export async function payReservation(id, testScenario, campaignId = null) {
  const { token } = await request('/api/auth/csrf')
  return request(`/api/reservations/${id}/payment`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
    body: JSON.stringify({ testScenario, campaignId }),
  })
}
export function searchFlights({ origin, destination, date, sort = 'price', page = 1 }, signal) {
  const query = new URLSearchParams({ origin, destination, date, sort, page: String(page) })
  return request(`/api/flights?${query}`, { signal })
}
