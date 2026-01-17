import { useState } from 'react';

interface ProductRequestModalProps {
  product: {
    id: string;
    name: string;
    price?: number;
  };
  onClose: () => void;
  onSubmitted: () => void;
}

function ProductRequestModal({ product, onClose, onSubmitted }: ProductRequestModalProps) {
  const [email, setEmail] = useState('');
  const [name, setName] = useState('');
  const [suggestedPrice, setSuggestedPrice] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);

    try {
      const response = await fetch('/api/requests', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          productId: product.id,
          userEmail: email,
          userName: name,
          suggestedPrice: parseFloat(suggestedPrice),
        }),
      });

      if (response.ok) {
        onSubmitted();
      } else {
        alert('Error al crear la solicitud');
      }
    } catch (error) {
      console.error('Error:', error);
      alert('Error al crear la solicitud');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-content" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h2>Solicitar Precio</h2>
          <button className="modal-close" onClick={onClose}>×</button>
        </div>
        
        <div className="modal-body">
          <div className="product-summary">
            <h3>{product.name}</h3>
            <p>Precio actual: ${product.price?.toFixed(2) || '0.00'}</p>
          </div>

          <form onSubmit={handleSubmit}>
            <div className="form-group">
              <label htmlFor="email">Correo electrónico</label>
              <input
                type="email"
                id="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label htmlFor="name">Nombre</label>
              <input
                type="text"
                id="name"
                value={name}
                onChange={(e) => setName(e.target.value)}
                required
              />
            </div>

            <div className="form-group">
              <label htmlFor="price">Precio que estás dispuesto a pagar</label>
              <input
                type="number"
                id="price"
                step="0.01"
                min="0"
                value={suggestedPrice}
                onChange={(e) => setSuggestedPrice(e.target.value)}
                required
              />
            </div>

            <div className="modal-actions">
              <button type="button" onClick={onClose} className="btn-cancel">
                Cancelar
              </button>
              <button type="submit" className="btn-submit" disabled={submitting}>
                {submitting ? 'Enviando...' : 'Enviar Solicitud'}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>
  );
}

export default ProductRequestModal;
