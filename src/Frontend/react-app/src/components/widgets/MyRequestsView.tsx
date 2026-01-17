import React, { useState, useEffect, useCallback, useMemo } from 'react';
import { useWidgetProps } from '../../hooks/useWidgetProps';
import { AvailableOptionsWidget } from './AvailableOptionsWidget';

interface MyRequestsViewProps {
  onBack: () => void;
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

interface MyRequestsWidgetProps {
  requests?: ProductRequest[];
  count?: number;
  sessionId?: string;
  status?: "loading" | "completed" | "error";
}

export const MyRequestsView: React.FC<MyRequestsViewProps> = ({ onBack }) => {
  const [editingPriceId, setEditingPriceId] = useState<string | null>(null);
  const [editingPrice, setEditingPrice] = useState<string>('');

  // Leer datos del toolOutput usando useWidgetProps (similar a CatalogWidget)
  const widgetProps = useWidgetProps<MyRequestsWidgetProps>(() => ({}));

  // Resolver requests desde structuredContent o widgetProps
  const resolvedRequests = useMemo(() => {
    // Extract structuredContent if available
    const structuredContent = widgetProps && 'structuredContent' in widgetProps
      ? (widgetProps as MyRequestsWidgetProps & { structuredContent?: MyRequestsWidgetProps }).structuredContent
      : widgetProps;

    const requests = structuredContent?.requests ?? widgetProps?.requests ?? [];
    
    console.log('[MyRequestsView] Resolved requests:', {
      requestsCount: requests.length,
      hasWidgetProps: !!widgetProps,
      hasStructuredContent: !!(widgetProps && 'structuredContent' in widgetProps),
      widgetPropsKeys: widgetProps ? Object.keys(widgetProps) : [],
      firstRequest: requests[0] ? { id: requests[0].id, productName: requests[0].productName } : null
    });

    return requests;
  }, [widgetProps]);

  // Resolver status desde structuredContent o widgetProps
  const resolvedStatus = useMemo(() => {
    const structuredContent = widgetProps && 'structuredContent' in widgetProps
      ? (widgetProps as MyRequestsWidgetProps & { structuredContent?: MyRequestsWidgetProps }).structuredContent
      : widgetProps;

    return structuredContent?.status ?? widgetProps?.status ?? "loading";
  }, [widgetProps]);

  // Determinar loading state basado en status
  const loading = resolvedStatus === "loading" || (resolvedStatus === "completed" && !widgetProps);

  // Obtener sessionId de múltiples fuentes
  const getSessionId = useCallback(() => {
    if (typeof window === 'undefined') return '';
    
    const structuredContent = widgetProps && 'structuredContent' in widgetProps
      ? (widgetProps as MyRequestsWidgetProps & { structuredContent?: MyRequestsWidgetProps }).structuredContent
      : widgetProps;

    const widgetSessionId = structuredContent?.sessionId ||
                           widgetProps?.sessionId ||
                           (window as any).openai?.widgetState?.widgetSessionId || 
                           (window as any).openai?.toolOutput?.structuredContent?.sessionId ||
                           (window as any).openai?.structuredContent?.sessionId ||
                           (window as any).openai?.toolOutput?.cartId || 
                           (window as any).openai?.toolOutput?.structuredContent?.cartId ||
                           '';
    return widgetSessionId;
  }, [widgetProps]);

  // Notificar cambios de altura a ChatGPT cuando cambian los datos
  useEffect(() => {
    if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
      try {
        (window as any).openai.notifyIntrinsicHeight();
      } catch (error) {
        console.debug('notifyIntrinsicHeight not available:', error);
      }
    }
  }, [resolvedRequests, loading, editingPriceId]);

  // Función para recargar solicitudes manualmente (fallback si no hay datos en toolOutput)
  const reloadRequests = useCallback(async () => {
    const sessionId = getSessionId();
    if (!sessionId) return;

    try {
      // Use MCP tool callTool instead of direct HTTP fetch
      if (typeof window !== 'undefined' && (window as any).openai?.callTool) {
        const toolResult = await (window as any).openai.callTool('list_requests', {
          sessionId: sessionId || undefined,
        });

        // Extract requests from tool result
        // The response structure is: { structuredContent: { requests: [...], count: N, sessionId: "..." }, meta: {...} }
        const requestsData = toolResult?.structuredContent?.requests || [];
        
        // Update widgetState with sessionId from tool result if available
        // Note: The response uses 'meta' not 'metadata'
        const resultSessionId = toolResult?.meta?.['openai/widgetSessionId'] || 
                               toolResult?.metadata?.['openai/widgetSessionId'] ||
                               toolResult?.structuredContent?.sessionId ||
                               sessionId;
        
        if (resultSessionId && typeof window !== 'undefined' && (window as any).openai?.setWidgetState) {
          try {
            await (window as any).openai.setWidgetState({
              widgetSessionId: resultSessionId
            });
          } catch (error) {
            console.log('setWidgetState not available:', error);
          }
        }

        // Notify height change after reload
        setTimeout(() => {
          if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
            try {
              (window as any).openai.notifyIntrinsicHeight();
            } catch (error) {
              console.debug('notifyIntrinsicHeight not available:', error);
            }
          }
        }, 100);
      } else {
        // Fallback to HTTP if callTool is not available (for local development/testing)
        const response = await fetch(`/api/requests/session/${encodeURIComponent(sessionId)}`);
        if (!response.ok) {
          throw new Error('Error al obtener las solicitudes');
        }
        // Note: This won't update the UI since we're using resolvedRequests from toolOutput
        // This is only for local development/testing
      }
    } catch (error) {
      console.error('[MyRequestsView] Error reloading requests:', error);
    }
  }, [getSessionId]);

  const handleDelete = async (requestId: string) => {
    if (!confirm('¿Estás seguro de eliminar esta solicitud?')) return;

    try {
      const response = await fetch(`/api/requests/${requestId}`, {
        method: 'DELETE',
      });
      if (!response.ok) {
        throw new Error('Error al eliminar la solicitud');
      }
      // Recargar las solicitudes después de eliminar
      await reloadRequests();
    } catch (error) {
      console.error('Error deleting request:', error);
      alert('Error al eliminar la solicitud');
    }
  };

  const handleUpdatePrice = async (requestId: string) => {
    const price = parseFloat(editingPrice);
    if (isNaN(price) || price <= 0) {
      alert('El precio debe ser mayor a 0');
      return;
    }

    try {
      // Use MCP tool callTool instead of direct HTTP fetch
      if (typeof window !== 'undefined' && (window as any).openai?.callTool) {
        console.log('[MyRequestsView] Calling update_request tool with:', { requestId, suggestedPrice: price });
        await (window as any).openai.callTool('update_request', {
          requestId: requestId,
          suggestedPrice: price
        });
        
        setEditingPriceId(null);
        setEditingPrice('');
        // Recargar las solicitudes después de actualizar
        await reloadRequests();
      } else {
        // Fallback to HTTP if callTool is not available
        const response = await fetch(`/api/requests/${requestId}`, {
          method: 'PATCH',
          headers: {
            'Content-Type': 'application/json',
          },
          body: JSON.stringify({ suggestedPrice: price }),
        });
        if (!response.ok) {
          throw new Error('Error al actualizar la solicitud');
        }
        setEditingPriceId(null);
        setEditingPrice('');
        await reloadRequests();
      }
    } catch (error) {
      console.error('[MyRequestsView] Error updating request:', error);
      alert('Error al actualizar la solicitud');
    }
  };

  const handlePay = async (requestId: string) => {
    // Implementar lógica de pago
    alert('Funcionalidad de pago próximamente');
  };

  const getStatusBadge = (status: ProductRequest['status']) => {
    switch (status) {
      case 'Pending':
        return <span className="px-2 py-0.5 rounded-full text-xs font-semibold bg-yellow-100 text-yellow-800">Pendiente</span>;
      case 'Accepted':
        return <span className="px-2 py-0.5 rounded-full text-xs font-semibold bg-green-100 text-green-800">Aceptado</span>;
      case 'Rejected':
        return <span className="px-2 py-0.5 rounded-full text-xs font-semibold bg-red-100 text-red-800">Rechazado</span>;
      default:
        return <span className="px-2 py-0.5 rounded-full text-xs font-semibold bg-gray-100 text-gray-800">{status}</span>;
    }
  };

  return (
    <div className="w-full bg-white flex flex-col h-full">
      {/* Available Options */}
      <AvailableOptionsWidget context="requests" />
      
      {/* Header */}
      <div className="flex items-center justify-between px-5 py-3.5 bg-white border-b border-black/10">
        <div className="flex items-center gap-3">
          <button
            onClick={onBack}
            className="flex h-8 w-8 items-center justify-center rounded-full bg-black/5 text-black/70 transition-colors hover:bg-black/10 hover:text-black"
            aria-label="Volver al catálogo"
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
                d="M15 19l-7-7 7-7"
              />
            </svg>
          </button>
          <h1 className="text-lg font-bold text-black">Mis Solicitudes</h1>
        </div>
      </div>

      {/* Requests List */}
      <section className="flex-1 overflow-y-auto">
        {loading ? (
          <div className="py-16 px-4">
            <div className="text-center text-black/50">Cargando solicitudes...</div>
          </div>
        ) : resolvedRequests.length === 0 ? (
          <div className="py-16 px-4">
            <div className="text-center text-black/50">
              No se encontraron solicitudes para esta sesión.
            </div>
          </div>
        ) : (
          <div className="p-5 space-y-4">
            {resolvedRequests
              .filter((request) => request && request.id)
              .map((request) => {
                // Log invalid requests for debugging
                if (!request || !request.id) {
                  console.warn('[MyRequestsView] Invalid request data:', request);
                }
                
                return (
                  <div
                    key={request.id}
                    className="p-4 rounded-xl border-2 border-black/8 bg-white hover:border-black/15 transition-all"
                  >
                    <div className="flex gap-4">
                      {/* Product Image */}
                      {request.productImage && (
                        <div className="relative h-20 w-20 flex-shrink-0 overflow-hidden rounded-lg bg-black/[0.02]">
                          <img
                            src={request.productImage}
                            alt={request.productName || 'Producto'}
                            className="h-full w-full object-contain"
                            onError={(e) => {
                              console.error('[MyRequestsView] Error loading image:', request.productImage);
                              (e.target as HTMLImageElement).style.display = 'none';
                            }}
                          />
                        </div>
                      )}

                  {/* Request Info */}
                  <div className="flex-1 min-w-0">
                    <div className="flex items-start justify-between gap-2 mb-2">
                      <h3 className="text-base font-bold text-black line-clamp-2">{request.productName}</h3>
                      {getStatusBadge(request.status)}
                    </div>

                    <div className="space-y-2 text-sm">
                      <div className="flex items-center justify-between">
                        <span className="text-black/60">Precio sugerido:</span>
                        <span className="font-semibold text-black">${typeof request.suggestedPrice === 'number' ? request.suggestedPrice.toFixed(2) : '0.00'}</span>
                      </div>

                      {request.adminAcceptedPrice != null && typeof request.adminAcceptedPrice === 'number' && (
                        <div className="flex items-center justify-between">
                          <span className="text-black/60">Precio aceptado:</span>
                          <span className="font-semibold text-green-600">${request.adminAcceptedPrice.toFixed(2)}</span>
                        </div>
                      )}

                      {request.status === 'Pending' && (
                        <div className="pt-2 border-t border-black/5">
                          {editingPriceId === request.id ? (
                            <div className="flex gap-2">
                              <input
                                type="number"
                                value={editingPrice}
                                onChange={(e) => setEditingPrice(e.target.value)}
                                placeholder="Nuevo precio"
                                step="0.01"
                                min="0.01"
                                className="flex-1 px-3 py-1.5 text-sm border-2 border-black/15 rounded-lg focus:outline-none focus:ring-2 focus:ring-black/15"
                              />
                              <button
                                onClick={() => handleUpdatePrice(request.id)}
                                className="px-3 py-1.5 text-xs font-semibold bg-black text-white rounded-lg hover:bg-black/90"
                              >
                                Guardar
                              </button>
                              <button
                                onClick={() => {
                                  setEditingPriceId(null);
                                  setEditingPrice('');
                                }}
                                className="px-3 py-1.5 text-xs font-semibold border border-black/15 rounded-lg hover:bg-black/5"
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
                              className="text-xs text-black/60 hover:text-black underline bg-transparent border-none p-0"
                            >
                              Modificar precio sugerido
                            </button>
                          )}
                        </div>
                      )}

                      {request.status === 'Rejected' && request.adminComment && (
                        <div className="pt-2 border-t border-black/5">
                          <p className="text-xs text-red-600">
                            <span className="font-semibold">Comentario:</span> {request.adminComment}
                          </p>
                        </div>
                      )}

                      {request.status === 'Accepted' && (
                        <div className="pt-2 border-t border-black/5">
                          <button
                            onClick={() => handlePay(request.id)}
                            className="w-full px-4 py-2 text-sm font-semibold bg-green-600 text-white rounded-lg hover:bg-green-700 transition-colors"
                          >
                            Pagar
                          </button>
                        </div>
                      )}

                      <div className="flex items-center justify-between pt-2 border-t border-black/5">
                        <span className="text-xs text-black/50">
                          {new Date(request.createdAt).toLocaleDateString('es-ES')}
                        </span>
                        <button
                          onClick={() => handleDelete(request.id)}
                          className="flex items-center justify-center w-8 h-8 rounded-full hover:bg-red-50 transition-colors text-red-600 hover:text-red-700"
                          aria-label="Eliminar solicitud"
                        >
                          <svg
                            className="w-4 h-4"
                            fill="none"
                            stroke="currentColor"
                            viewBox="0 0 24 24"
                          >
                            <path
                              strokeLinecap="round"
                              strokeLinejoin="round"
                              strokeWidth={2}
                              d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16"
                            />
                          </svg>
                        </button>
                      </div>
                    </div>
                  </div>
                    </div>
                  </div>
                );
              })}
          </div>
        )}
      </section>
    </div>
  );
};
