import { render } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import App from '../app/App'
import { AuthProvider } from '../features/auth/AuthProvider'
import { LanguageProvider } from '../i18n/LanguageProvider'

export function renderApp(initialEntries: string[] = ['/']) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <LanguageProvider>
        <AuthProvider>
          <App />
        </AuthProvider>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

export function axiosResponse<T>(data: T) {
  return {
    data,
    status: 200,
    statusText: 'OK',
    headers: {},
    config: { headers: {} },
  } as never
}
