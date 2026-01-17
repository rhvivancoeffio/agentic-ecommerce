import React, { useState, useEffect } from 'react';

interface MyRequestsModalProps {
  onClose: () => void;
}

interface ProductRequest {
  id: string;
  productId: string;
  productName: string;
  productImage: string;
  suggestedPrice: number;
  adminAcceptedPrice?: number;
  status: 'Pending' | 'Accepted' | 'Rejected';
  adminComment?: string;
  createdAt: string;
}

export const MyRequestsModal: React.FC<MyRequestsModalProps> = ({ onClose }) => {
  const [email, setEmail] = useState('');
  const [requests, setRequests] = useState<ProductRequest[]>([]);
  const [loading, setLoading] = useState(false);
  const [editingPriceId, setEditingPriceId] = useState<string | null>(null);
  const [editingPrice, setEditingPrice] = useState<string>('');

  const fetchRequests = async () => {
    if (!email.trim()) return;
    
    setLoading(true);
    try {
      const response = await fetch(`/api/requests/user/${encodeURIComponent(email.trim())}`);
      if (!response.ok) {
        throw new Error('Error al obtener las solicitudes');
      }
      const data = await response.json();
      setRequests(data || []);
    } catch (error) {
      console.error('Error fetching requests:', error);
      setRequests([]);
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
      } else {
        alert('Error al eliminar la solicitud');
      }
    } catch (error) {
      console.error('Error deleting request:', error);
      alert('Error al eliminar la solicitud');
    }
  };

  const handleUpdatePrice = async (requestId: string) => {
    const price = parseFloat(editingPrice);
    if (isNaN(price) || price <= 0) {
      alert('El precio debe ser un número mayor a 0');
      return;
    }

    try {
      const response = await fetch(`/api/requests/${requestId}`, {
        method: 'PUT',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          requestId,
          suggestedPrice: price,
        }),
      });

      if (response.ok) {
        setEditingPriceId(null);
        setEditingPrice('');
        fetchRequests();
      } else {
        alert('Error al actualizar el precio');
      }
    } catch (error) {
      console.error('Error updating request:', error);
      alert('Error al actualizar el precio');
    }
  };

  const handlePay = (request: ProductRequest) => {
    // TODO: Implementar lógica de pago
    alert(`Procesando pago por $${request.adminAcceptedPrice?.toFixed(2)} para ${request.productName}`);
  };

  const getStatusBadge = (status: string) => {
    const statusConfig: Record<string, { label: string; className: string }> = {
      Pending: { 
        label: 'Pendiente', 
        className: 'px-3 py-1 rounded-full text-xs font-semibold bg-yellow-100 text-yellow-800' 
      },
      Accepted: { 
        label: 'Aceptado', 
        className: 'px-3 py-1 rounded-full text-xs font-semibold bg-green-100 text-green-800' 
      },
      Rejected: { 
        label: 'Rechazado', 
        className: 'px-3 py-1 rounded-full text-xs font-semibold bg-red-100 text-red-800' 
      },
    };
    const config = statusConfig[status] || { label: status, className: 'px-3 py-1 rounded-full text-xs font-semibold bg-gray-100 text-gray-800' };
    return <span className={config.className}>{config.label}</span>;
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-start justify-center bg-black/50 p-4 overflow-y-auto"
      onClick={onClose}
      style={{ paddingTop: '2rem', paddingBottom: '2rem' }}
    >
      <div
        className="relative w-full max-w-3xl max-h-[calc(100vh-4rem)] rounded-2xl bg-white shadow-xl my-auto flex flex-col overflow-hidden"
        onClick={(e) => e.stopPropagation()}
      >
        {/* Close Button */}
        <button
          onClick={onClose}
          className="absolute right-4 top-4 z-10 flex h-8 w-8 items-center justify-center rounded-full bg-white/90 text-black/70 transition-colors hover:bg-white hover:text-black"
          aria-label="Close modal"
        >
          <svg
            className="h-5 w-5"
            fill="none"
            stroke="currentColor"
            viewBox="0 0 24 24"
          >
            <path
              strokeLinecap="round"
              strokeLinejoin="round"
              strokeWidth={2}
              d="M6 18L18 6M6 6l12 12"
            />
          </svg>
        </button>

        {/* Header */}
        <div className="p-6 border-b border-black/10 bg-white">
          <h2 className="text-2xl font-bold text-black">Mis Solicitudes</h2>
          <p className="text-sm text-black/60 mt-1">Gestiona tus solicitudes de descuento</p>
        </div>

        {/* Email Input */}
        <div className="px-6 pt-4 pb-2 border-b border-black/5">
          <div className="flex gap-3">
            <input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              onKeyPress={(e) => {
                if (e.key === 'Enter') {
                  fetchRequests();
                }
              }}
              placeholder="Ingresa tu correo electrónico"
              className="flex-1 px-4 py-2.5 text-sm font-medium border-2 border-black/15 rounded-lg bg-white text-black shadow-sm hover:border-black/30 focus:outline-none focus:ring-2 focus:ring-black/15 focus:border-black/40 transition-all"
            />
            <button
              onClick={fetchRequests}
              disabled={!email.trim() || loading}
              className="px-6 py-2.5 text-sm font-semibold bg-black text-white rounded-lg hover:bg-black/90 transition-colors shadow-sm hover:shadow-md disabled:opacity-50 disabled:cursor-not-allowed"
            >
              Buscar
            </button>
          </div>
        </div>

        {/* Requests List */}
        <div className="flex-1 overflow-y-auto p-6">
          {loading ? (
            <div className="py-12 text-center">
              <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-black"></div>
              <p className="mt-4 text-sm text-black/60">Cargando solicitudes...</p>
            </div>
          ) : requests.length === 0 && email ? (
            <div className="py-12 text-center">
              <svg
                className="mx-auto h-16 w-16 text-black/20 mb-4"
                fill="none"
                stroke="currentColor"
                viewBox="0 0 24 24"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth={2}
                  d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"
                />
              </svg>
              <p className="text-lg font-medium text-black/60">No hay solicitudes para este correo</p>
              <p className="text-sm text-black/40 mt-1">Crea una solicitud desde el catálogo</p>
            </div>
          ) : requests.length === 0 ? (
            <div className="py-12 text-center">
              <p className="text-sm text-black/60">Ingresa tu correo para ver tus solicitudes</p>
            </div>
          ) : (
            <div className="space-y-4">
              {requests.map((request) => (
                <div
                  key={request.id}
                  className="p-5 rounded-xl border-2 border-black/8 bg-white hover:border-black/15 transition-all"
                >
                  <div className="flex gap-4">
                    {/* Product Image */}
                    {request.productImage && (
                      <div className="relative h-24 w-24 flex-shrink-0 overflow-hidden rounded-lg bg-black/[0.02]">
                        <img
                          src={request.productImage}
                          alt={request.productName}
                          className="h-full w-full object-contain"
                        />
                      </div>
                    )}

                    {/* Request Details */}
                    <div className="flex-1 min-w-0">
                      <div className="flex items-start justify-between gap-4 mb-3">
                        <div className="flex-1 min-w-0">
                          <h3 className="text-lg font-bold text-black mb-1 break-words">
                            {request.productName}
                          </h3>
                          <div className="flex items-center gap-2">
                            {getStatusBadge(request.status)}
                            <span className="text-xs text-black/50">
                              {new Date(request.createdAt).toLocaleDateString('es-ES')}
                            </span>
                          </div>
                        </div>
                      </div>

                      {/* Prices */}
                      <div className="space-y-2 mb-4">
                        <div className="flex items-center gap-2">
                          <span className="text-sm font-semibold text-black/70">Precio sugerido:</span>
                          <span className="text-base font-bold text-black">${request.suggestedPrice.toFixed(2)}</span>
                        </div>
                        {request.adminAcceptedPrice && (
                          <div className="flex items-center gap-2">
                            <span className="text-sm font-semibold text-black/70">Precio aceptado:</span>
                            <span className="text-base font-bold text-green-600">${request.adminAcceptedPrice.toFixed(2)}</span>
                          </div>
                        )}
                        {request.adminComment && (
                          <div className="mt-2 p-3 rounded-lg bg-red-50 border border-red-200">
                            <p className="text-xs font-semibold text-red-800 mb-1">Comentario del administrador:</p>
                            <p className="text-sm text-red-700">{request.adminComment}</p>
                          </div>
                        )}
                      </div>

                      {/* Actions */}
                      <div className="flex items-center gap-3 flex-wrap">
                        {request.status === 'Pending' && (
                          <>
                            {editingPriceId === request.id ? (
                              <div className="flex items-center gap-2 flex-1 min-w-[200px]">
                                <div className="relative flex-1">
                                  <span className="absolute left-3 top-1/2 -translate-y-1/2 text-black/60 font-medium">$</span>
                                  <input
                                    type="number"
                                    value={editingPrice}
                                    onChange={(e) => setEditingPrice(e.target.value)}
                                    placeholder="Nuevo precio"
                                    step="0.01"
                                    min="0.01"
                                    className="w-full pl-8 pr-3 py-2 text-sm font-medium border-2 border-black/15 rounded-lg bg-white text-black focus:outline-none focus:ring-2 focus:ring-black/15 focus:border-black/40"
                                    onKeyPress={(e) => {
                                      if (e.key === 'Enter') {
                                        handleUpdatePrice(request.id);
                                      }
                                    }}
                                  />
                                </div>
                                <button
                                  onClick={() => handleUpdatePrice(request.id)}
                                  className="px-4 py-2 text-sm font-semibold bg-black text-white rounded-lg hover:bg-black/90 transition-colors"
                                >
                                  Guardar
                                </button>
                                <button
                                  onClick={() => {
                                    setEditingPriceId(null);
                                    setEditingPrice('');
                                  }}
                                  className="px-4 py-2 text-sm font-semibold border-2 border-black/15 rounded-lg bg-white text-black hover:bg-black/[0.02] transition-colors"
                                >
                                  Cancelar
                                </button>
                              </div>
                            ) : (
                              <button
                                onClick={() => {
                                  setEditingPriceId(request.id);
                                  setEditingPrice(request.suggestedPrice.toString());
                                }}
                                className="px-4 py-2 text-sm font-semibold border-2 border-black/15 rounded-lg bg-white text-black hover:bg-black/[0.02] transition-colors"
                              >
                                Modificar precio
                              </button>
                            )}
                          </>
                        )}

                        {request.status === 'Accepted' && request.adminAcceptedPrice && (
                          <button
                            onClick={() => handlePay(request)}
                            className="px-6 py-2 text-sm font-semibold bg-green-600 text-white rounded-lg hover:bg-green-700 transition-colors shadow-sm hover:shadow-md"
                          >
                            Pagar
                          </button>
                        )}

                        <button
                          onClick={() => handleDelete(request.id)}
                          className="px-4 py-2 text-sm font-semibold border-2 border-red-200 rounded-lg bg-white text-red-600 hover:bg-red-50 transition-colors"
                        >
                          Eliminar
                        </button>
                      </div>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
