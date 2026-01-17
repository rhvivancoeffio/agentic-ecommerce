import { useState, useEffect } from 'react';

interface MyRequestsModalProps {
  onClose: () => void;
}

interface ProductRequest {
  id: string;
  productName: string;
  suggestedPrice?: number;
  acceptedPrice?: number;
  status: 'Pending' | 'Accepted' | 'Rejected';
  adminComment?: string;
}

function MyRequestsModal({ onClose }: MyRequestsModalProps) {
  const [email, setEmail] = useState('');
  const [requests, setRequests] = useState<ProductRequest[]>([]);
  const [loading, setLoading] = useState(false);

  const fetchRequests = async () => {
    if (!email) return;
    
    setLoading(true);
    try {
      const response = await fetch(`/api/requests/user/${encodeURIComponent(email)}`);
      const data = await response.json();
      setRequests(data || []);
    } catch (error) {
      console.error('Error fetching requests:', error);
    } finally {
      setLoading(false);
    }
  };

  const handleDelete = async (requestId: string) => {
    if (!confirm('¿Estás seguro de eliminar esta solicitud?')) return;

    try {
      const response = await fetch(`/api/requests/${requestId}`, {
        method: 'DELETE',
      });

      if (response.ok) {
        fetchRequests();
      }
    } catch (error) {
      console.error('Error deleting request:', error);
    }
  };

  const handleUpdatePrice = async (requestId: string, newPrice: string) => {
    try {
      const response = await fetch(`/api/requests/${requestId}`, {
        method: 'PUT',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          requestId,
          suggestedPrice: parseFloat(newPrice),
        }),
      });

      if (response.ok) {
        fetchRequests();
      }
    } catch (error) {
      console.error('Error updating request:', error);
    }
  };

  const getStatusBadge = (status: string) => {
    const statusMap: Record<string, { label: string; class: string }> = {
      Pending: { label: 'Pendiente', class: 'status-pending' },
      Accepted: { label: 'Aceptado', class: 'status-accepted' },
      Rejected: { label: 'Rechazado', class: 'status-rejected' },
    };
    const statusInfo = statusMap[status] || { label: status, class: 'status-unknown' };
    return <span className={`status-badge ${statusInfo.class}`}>{statusInfo.label}</span>;
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-content modal-large" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h2>Mis Solicitudes</h2>
          <button className="modal-close" onClick={onClose}>×</button>
        </div>
        
        <div className="modal-body">
          <div className="form-group">
            <label htmlFor="request-email">Correo electrónico</label>
            <div style={{ display: 'flex', gap: '0.5rem' }}>
              <input
                type="email"
                id="request-email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="Ingresa tu correo"
              />
              <button type="button" onClick={fetchRequests} className="btn-search">
                Buscar
              </button>
            </div>
          </div>

          {loading ? (
            <div className="loading">Cargando solicitudes...</div>
          ) : requests.length === 0 && email ? (
            <div className="empty-state">No hay solicitudes para este correo</div>
          ) : (
            <div className="requests-list">
              {requests.map((request) => (
                <div key={request.id} className="request-item">
                  <div className="request-header">
                    <h4>{request.productName}</h4>
                    {getStatusBadge(request.status)}
                  </div>
                  
                  <div className="request-details">
                    <p><strong>Precio sugerido:</strong> ${request.suggestedPrice?.toFixed(2)}</p>
                    {request.acceptedPrice && (
                      <p><strong>Precio aceptado:</strong> ${request.acceptedPrice.toFixed(2)}</p>
                    )}
                    {request.adminComment && (
                      <p><strong>Comentario:</strong> {request.adminComment}</p>
                    )}
                  </div>

                  <div className="request-actions">
                    {request.status === 'Pending' && (
                      <div className="update-price-form">
                        <input
                          type="number"
                          step="0.01"
                          placeholder="Nuevo precio"
                          onKeyPress={(e) => {
                            if (e.key === 'Enter') {
                              handleUpdatePrice(request.id, (e.target as HTMLInputElement).value);
                            }
                          }}
                        />
                        <button
                          onClick={(e) => {
                            const input = e.target.previousElementSibling as HTMLInputElement;
                            handleUpdatePrice(request.id, input.value);
                          }}
                        >
                          Actualizar
                        </button>
                      </div>
                    )}
                    
                    {request.status === 'Accepted' && (
                      <button className="btn-pay">Pagar</button>
                    )}
                    
                    <button
                      className="btn-delete"
                      onClick={() => handleDelete(request.id)}
                    >
                      Eliminar
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

export default MyRequestsModal;
