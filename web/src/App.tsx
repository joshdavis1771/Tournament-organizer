import { Route, Routes } from 'react-router'
import { Layout } from './components/Layout'
import { RequireAuth } from './components/RequireAuth'
import { CreateTournamentPage } from './pages/CreateTournamentPage'
import { LeaderboardPage } from './pages/LeaderboardPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { PlayerPage } from './pages/PlayerPage'
import { RegisterPage } from './pages/RegisterPage'
import { SignInPage } from './pages/SignInPage'
import { TournamentListPage } from './pages/TournamentListPage'
import { TournamentPage } from './pages/TournamentPage'

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<TournamentListPage />} />
        <Route path="tournaments/new" element={<RequireAuth><CreateTournamentPage /></RequireAuth>} />
        <Route path="tournaments/:id" element={<TournamentPage />} />
        <Route path="players/:id" element={<PlayerPage />} />
        <Route path="leaderboard" element={<LeaderboardPage />} />
        <Route path="sign-in" element={<SignInPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
