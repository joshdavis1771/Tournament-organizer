import { Link, NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/useAuth'

export function Layout() {
  const { player, signOut } = useAuth()

  return (
    <>
      <a className="skip-link" href="#main">Skip to content</a>
      <header className="site-header">
        <Link to="/" className="logo">Bracket Night</Link>
        <nav aria-label="Main">
          <NavLink to="/" end>Tournaments</NavLink>
          <NavLink to="/leaderboard">Leaderboard</NavLink>
          {player ? (
            <>
              <NavLink to={`/players/${player.id}`}>{player.gamerTag}</NavLink>
              <button type="button" className="link-button" onClick={signOut}>Sign out</button>
            </>
          ) : (
            <>
              <NavLink to="/sign-in">Sign in</NavLink>
              <NavLink to="/register">Register</NavLink>
            </>
          )}
        </nav>
      </header>
      <main id="main">
        <Outlet />
      </main>
    </>
  )
}
