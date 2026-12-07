import { BrowserRouter, Route, Routes } from 'react-router'
import { Layout } from './components/Layout'
import { ToastProvider } from './components/Toast'
import { Empty } from './components/ui'

export default function App() {
  return (
    <ToastProvider>
      <BrowserRouter>
        <Routes>
          <Route element={<Layout />}>
            <Route path="*" element={<Empty>Página no encontrada.</Empty>} />
          </Route>
        </Routes>
      </BrowserRouter>
    </ToastProvider>
  )
}
