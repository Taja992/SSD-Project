import { useAuth } from "react-oidc-context";
import { Link, Navigate, NavLink, Route, Routes, useLocation } from "react-router";
import { APP_ROLES, useSession } from "./session";
import Dashboard from "./pages/Dashboard";
import FindingDetail from "./pages/FindingDetail";
import FindingsList from "./pages/FindingsList";
import NewFinding from "./pages/NewFinding";
import Probes from "./pages/Probes";
import ReportVulnerability from "./pages/ReportVulnerability";
import "./App.css";

export default function App() {
  const auth = useAuth();
  const { pathname } = useLocation();

  // The ONE page that needs no sign-in (AUTH-03). Checked first, so a stranger
  // never waits for - or sees - the sign-in flow. It calls only the anonymous
  // endpoint; nothing behind the gate below is reachable from here.
  if (pathname === "/report") {
    return <ReportVulnerability />;
  }

  if (auth.isLoading) {
    return <div className="state">authenticating…</div>;
  }

  if (auth.error) {
    return (
      <div className="state" data-tone="danger">
        {auth.error.message}
      </div>
    );
  }

  // Every other page needs a signed-in user.
  if (!auth.isAuthenticated) {
    return (
      <div className="gate">
        <div className="gate-card">
          <h1>Vulnerability Management</h1>
          <p>Sign in to continue.</p>
          <button className="btn-primary" onClick={() => void auth.signinRedirect()}>
            Sign in with Keycloak
          </button>
          <div className="gate-foot">
            This application never sees your password.
            <br />
            Authentication is delegated to Keycloak.
          </div>
          <div className="gate-foot">
            Not on staff? <Link to="/report">Report a vulnerability</Link>
          </div>
        </div>
      </div>
    );
  }

  return <Layout />;
}

function Layout() {
  const { username, roles, isAnalystOrPm, signOut } = useSession();
  const appRoles = roles.filter((r) => (APP_ROLES as readonly string[]).includes(r));

  return (
    <div className="app">
      <header className="topbar">
        <span className="wordmark">
          vms<span>/</span>tracker
        </span>
        <nav className="nav">
          <NavLink to="/dashboard">Dashboard</NavLink>
          <NavLink to="/findings" end>
            Findings
          </NavLink>
          {/* Hidden for UX only - the API refuses non-Analyst/PM creates with 403. */}
          {isAnalystOrPm && <NavLink to="/findings/new">New finding</NavLink>}
          <NavLink to="/probes">Probes</NavLink>
        </nav>
        <div className="whoami">
          <span>{username}</span>
          {appRoles.map((r) => (
            <span key={r} className="role" data-app="true">
              {r}
            </span>
          ))}
          <button className="btn-quiet" onClick={signOut}>
            sign out
          </button>
        </div>
      </header>

      <main>
        <Routes>
          <Route path="/" element={<Navigate to="/dashboard" replace />} />
          <Route path="/dashboard" element={<Dashboard />} />
          <Route path="/findings" element={<FindingsList />} />
          <Route path="/findings/new" element={<NewFinding />} />
          <Route path="/findings/:id" element={<FindingDetail />} />
          <Route path="/probes" element={<Probes />} />
          <Route path="*" element={<p className="empty">Page not found.</p>} />
        </Routes>
      </main>
    </div>
  );
}
