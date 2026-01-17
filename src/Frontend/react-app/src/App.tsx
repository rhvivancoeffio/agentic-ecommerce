import { useState } from 'react';
import { CatalogWidget } from './components/widgets/CatalogWidget';
import { MyRequestsModal } from './components/widgets/MyRequestsModal';
import './App.css';

function App() {
  const [showMyRequests, setShowMyRequests] = useState(false);

  return (
    <div className="app">
      <header className="app-header">
        <h1>Agentic Ecommerce</h1>
        <button 
          className="btn-my-requests"
          onClick={() => setShowMyRequests(true)}
        >
          Mis Solicitudes
        </button>
      </header>
      
      <main>
        <CatalogWidget />
      </main>

      {showMyRequests && (
        <MyRequestsModal 
          onClose={() => setShowMyRequests(false)} 
        />
      )}
    </div>
  );
}

export default App;
