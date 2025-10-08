import { useEffect } from 'react';
import { BrowserRouter, Routes, Route, NavLink, Navigate } from 'react-router-dom';
import { signalRService } from './services/signalr';
import Dashboard from './components/Dashboard';
import Services from './components/Services';
import Jobs from './components/Jobs';
import Channels from './components/Channels';
import './App.css';

function App() {
  useEffect(() => {
    signalRService.connect();

    return () => {
      signalRService.disconnect();
    };
  }, []);

  return (
    <BrowserRouter>
      <div className="app">
        <nav className="sidebar">
          <div className="logo">
            <h2>JobCentre</h2>
            <p>Management Console</p>
          </div>
          <ul className="nav-menu">
            <li>
              <NavLink to="/dashboard" className={({ isActive }) => isActive ? 'active' : ''}>
                📊 Dashboard
              </NavLink>
            </li>
            <li>
              <NavLink to="/services" className={({ isActive }) => isActive ? 'active' : ''}>
                🔧 Services
              </NavLink>
            </li>
            <li>
              <NavLink to="/jobs" className={({ isActive }) => isActive ? 'active' : ''}>
                💼 Jobs
              </NavLink>
            </li>
            <li>
              <NavLink to="/channels" className={({ isActive }) => isActive ? 'active' : ''}>
                📡 Channels
              </NavLink>
            </li>
          </ul>
        </nav>

        <main className="main-content">
          <Routes>
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
            <Route path="/dashboard" element={<Dashboard />} />
            <Route path="/services" element={<Services />} />
            <Route path="/jobs" element={<Jobs />} />
            <Route path="/channels" element={<Channels />} />
          </Routes>
        </main>
      </div>
    </BrowserRouter>
  );
}

export default App;
