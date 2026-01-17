import React, { useState } from 'react';

interface Product {
  id: string;
  name: string;
  price: number;
  imageUrls?: string[];
  imageUrl?: string;
}

interface DiscountRequestModalProps {
  product: Product | null;
  onClose: () => void;
  onSubmit: (data: { email: string; name: string; suggestedPrice: number }) => Promise<void>;
}

export const DiscountRequestModal: React.FC<DiscountRequestModalProps> = ({
  product,
  onClose,
  onSubmit,
}) => {
  const [email, setEmail] = useState('');
  const [name, setName] = useState('');
  const [suggestedPrice, setSuggestedPrice] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (!product) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    // Validaciones
    if (!email.trim()) {
      setError('El correo electrónico es requerido');
      return;
    }
    if (!name.trim()) {
      setError('El nombre es requerido');
      return;
    }
    const price = parseFloat(suggestedPrice);
    if (isNaN(price) || price <= 0) {
      setError('El precio debe ser mayor a 0');
      return;
    }
    if (price > product.price) {
      setError(`El precio no debe ser mayor al precio del producto ($${product.price.toFixed(2)})`);
      return;
    }

    setIsSubmitting(true);
    try {
      await onSubmit({
        email: email.trim(),
        name: name.trim(),
        suggestedPrice: price,
      });
      onClose();
    } catch (err) {
      setError('Error al enviar la solicitud. Por favor intenta de nuevo.');
      console.error('Error submitting discount request:', err);
    } finally {
      setIsSubmitting(false);
    }
  };

  const productImage = product.imageUrls && product.imageUrls.length > 0
    ? product.imageUrls[0]
    : product.imageUrl || '';

  return (
    <div
      className="fixed inset-0 z-50 flex items-start justify-center bg-black/50 p-4 overflow-y-auto"
      onClick={onClose}
      style={{ paddingTop: '2rem', paddingBottom: '2rem' }}
    >
      <div
        className="relative w-full max-w-lg max-h-[calc(100vh-4rem)] rounded-2xl bg-white shadow-xl my-auto flex flex-col overflow-hidden"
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
          <h2 className="text-2xl font-bold text-black">Quiero un Descuento</h2>
          <p className="text-sm text-black/60 mt-1">Solicita un precio especial para este producto</p>
        </div>

        {/* Product Info */}
        <div className="px-6 pt-4 pb-2 border-b border-black/5">
          <div className="flex gap-4">
            {productImage && (
              <div className="relative h-20 w-20 flex-shrink-0 overflow-hidden rounded-lg bg-black/[0.02]">
                <img
                  src={productImage}
                  alt={product.name}
                  className="h-full w-full object-contain"
                />
              </div>
            )}
            <div className="flex-1 min-w-0">
              <h3 className="text-lg font-bold text-black mb-1 line-clamp-2">{product.name}</h3>
              <p className="text-xl font-bold text-black">${product.price.toFixed(2)}</p>
            </div>
          </div>
        </div>

        {/* Form */}
        <form onSubmit={handleSubmit} className="flex-1 overflow-y-auto p-6">
          {error && (
            <div className="mb-4 p-3 rounded-lg bg-red-50 border border-red-200">
              <p className="text-sm text-red-700">{error}</p>
            </div>
          )}

          <div className="space-y-4">
            {/* Email */}
            <div>
              <label htmlFor="discount-email" className="block text-sm font-semibold text-black/80 mb-2">
                Correo electrónico *
              </label>
              <input
                type="email"
                id="discount-email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="tu@correo.com"
                required
                className="w-full px-4 py-2.5 text-sm font-medium border-2 border-black/15 rounded-lg bg-white text-black shadow-sm hover:border-black/30 focus:outline-none focus:ring-2 focus:ring-black/15 focus:border-black/40 transition-all"
                disabled={isSubmitting}
              />
            </div>

            {/* Name */}
            <div>
              <label htmlFor="discount-name" className="block text-sm font-semibold text-black/80 mb-2">
                Nombre *
              </label>
              <input
                type="text"
                id="discount-name"
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Tu nombre completo"
                required
                className="w-full px-4 py-2.5 text-sm font-medium border-2 border-black/15 rounded-lg bg-white text-black shadow-sm hover:border-black/30 focus:outline-none focus:ring-2 focus:ring-black/15 focus:border-black/40 transition-all"
                disabled={isSubmitting}
              />
            </div>

            {/* Suggested Price */}
            <div>
              <label htmlFor="discount-price" className="block text-sm font-semibold text-black/80 mb-2">
                Precio dispuesto a pagar *
              </label>
              <div className="relative">
                <span className="absolute left-4 top-1/2 -translate-y-1/2 text-black/60 font-medium">$</span>
                <input
                  type="number"
                  id="discount-price"
                  value={suggestedPrice}
                  onChange={(e) => {
                    const value = e.target.value;
                    setSuggestedPrice(value);
                    // Validación en tiempo real
                    if (value) {
                      const price = parseFloat(value);
                      if (!isNaN(price)) {
                        if (price <= 0) {
                          setError('El precio debe ser mayor a 0');
                        } else if (price > product.price) {
                          setError(`El precio no debe ser mayor al precio del producto ($${product.price.toFixed(2)})`);
                        } else {
                          setError(null);
                        }
                      }
                    } else {
                      setError(null);
                    }
                  }}
                  placeholder="0.00"
                  step="0.01"
                  min="0.01"
                  max={product.price}
                  required
                  className="w-full pl-8 pr-4 py-2.5 text-sm font-medium border-2 border-black/15 rounded-lg bg-white text-black shadow-sm hover:border-black/30 focus:outline-none focus:ring-2 focus:ring-black/15 focus:border-black/40 transition-all"
                  disabled={isSubmitting}
                />
              </div>
              <p className="mt-1 text-xs text-black/50">
                Precio actual: ${product.price.toFixed(2)} • Debe ser mayor a $0.00 y menor o igual a ${product.price.toFixed(2)}
              </p>
            </div>
          </div>

          {/* Actions */}
          <div className="flex gap-3 mt-6 pt-4 border-t border-black/5">
            <button
              type="button"
              onClick={onClose}
              className="flex-1 px-4 py-2.5 text-sm font-semibold border-2 border-black/15 rounded-lg bg-white text-black hover:bg-black/[0.02] transition-colors"
              disabled={isSubmitting}
            >
              Cancelar
            </button>
            <button
              type="submit"
              className="flex-1 px-4 py-2.5 text-sm font-semibold bg-black text-white rounded-lg hover:bg-black/90 transition-colors shadow-sm hover:shadow-md disabled:opacity-50 disabled:cursor-not-allowed"
              disabled={isSubmitting}
            >
              {isSubmitting ? 'Enviando...' : 'Enviar Solicitud'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
