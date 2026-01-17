import React, { useState, useEffect } from 'react';
import { useLocalStorage } from '../../hooks/useLocalStorage';
import { Toast } from './Toast';

interface Product {
  id: string;
  name: string;
  price: number;
  imageUrls?: string[];
  imageUrl?: string;
}

interface DiscountRequestFormProps {
  product: Product;
  onClose: () => void;
  onSubmit: (data: { email: string; name: string; suggestedPrice: number }) => Promise<void>;
}

interface UserData {
  email: string;
  name: string;
}

export const DiscountRequestForm: React.FC<DiscountRequestFormProps> = ({
  product,
  onClose,
  onSubmit,
}) => {
  // Load user data from localStorage
  const [userData, setUserData] = useLocalStorage<UserData>('discountRequestUserData', { email: '', name: '' });
  
  const [email, setEmail] = useState('');
  const [name, setName] = useState('');
  const [suggestedPrice, setSuggestedPrice] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isClosing, setIsClosing] = useState(false);
  const [isOpening, setIsOpening] = useState(true);
  const [showToast, setShowToast] = useState(false);
  const [toastMessage, setToastMessage] = useState('');
  const [toastType, setToastType] = useState<'success' | 'error' | 'info'>('success');

  // Load user data from localStorage when component mounts
  useEffect(() => {
    if (userData.email) {
      setEmail(userData.email);
    }
    if (userData.name) {
      setName(userData.name);
    }
  }, []); // Only run on mount

  // Animación de entrada
  useEffect(() => {
    // Pequeño delay para activar la animación de entrada
    const timer = setTimeout(() => {
      setIsOpening(false);
    }, 10);
    return () => clearTimeout(timer);
  }, []);

  // Notificar cambios de altura a ChatGPT
  useEffect(() => {
    if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
      try {
        (window as any).openai.notifyIntrinsicHeight();
      } catch (error) {
        // Silently fail if method is not available
        console.debug('notifyIntrinsicHeight not available:', error);
      }
    }
  }, [error, email, name, suggestedPrice, isSubmitting, isClosing]);

  // Manejar el cierre con animación
  const handleClose = () => {
    setIsClosing(true);
    // Esperar a que termine la animación antes de cerrar
    setTimeout(() => {
      onClose();
    }, 300); // Duración de la animación
  };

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
      const trimmedEmail = email.trim();
      const trimmedName = name.trim();
      
      await onSubmit({
        email: trimmedEmail,
        name: trimmedName,
        suggestedPrice: price,
      });

      // Save user data to localStorage
      setUserData({
        email: trimmedEmail,
        name: trimmedName,
      });

      // Show success toast
      setToastMessage('¡Solicitud enviada exitosamente!');
      setToastType('success');
      setShowToast(true);

      // Notificar cambio de altura después de cerrar
      if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
        setTimeout(() => {
          try {
            (window as any).openai.notifyIntrinsicHeight();
          } catch (error) {
            // Silently fail if method is not available
            console.debug('notifyIntrinsicHeight not available:', error);
          }
        }, 100);
      }
    } catch (err) {
      setError('Error al enviar la solicitud. Por favor intenta de nuevo.');
      setToastMessage('Error al enviar la solicitud. Por favor intenta de nuevo.');
      setToastType('error');
      setShowToast(true);
      console.error('Error submitting discount request:', err);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <>
      {showToast && (
        <Toast
          message={toastMessage}
          type={toastType}
          onClose={() => setShowToast(false)}
        />
      )}
      <div 
        className={`mt-4 pt-4 border-t-2 border-black/10 overflow-hidden transition-all duration-300 ease-in-out ${
          isClosing 
            ? 'opacity-0 max-h-0 pt-0 mt-0' 
            : isOpening
            ? 'opacity-0 max-h-0 pt-0 mt-0'
            : 'opacity-100 max-h-[1000px]'
        }`}
      >
      <div className={`transition-all duration-300 ease-in-out ${
        isClosing 
          ? 'opacity-0 translate-y-[-10px]' 
          : isOpening
          ? 'opacity-0 translate-y-[-10px]'
          : 'opacity-100 translate-y-0'
      }`}>
        <div className="flex items-center justify-between mb-4">
          <h3 className="text-lg font-bold text-black">Quiero un Descuento</h3>
          <button
            onClick={handleClose}
            className="flex h-7 w-7 items-center justify-center rounded-full bg-black/5 text-black/70 transition-colors hover:bg-black/10 hover:text-black"
            aria-label="Cerrar formulario"
          >
          <svg
            className="h-4 w-4"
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
      </div>

      <form onSubmit={handleSubmit} className={`space-y-4 transition-all duration-300 ease-in-out delay-75 ${
        isClosing 
          ? 'opacity-0 translate-y-[-10px]' 
          : isOpening
          ? 'opacity-0 translate-y-[-10px]'
          : 'opacity-100 translate-y-0'
      }`}>
        {error && (
          <div className="p-3 rounded-lg bg-red-50 border border-red-200">
            <p className="text-sm text-red-700">{error}</p>
          </div>
        )}

        {/* Email */}
        <div>
          <label htmlFor={`discount-email-${product.id}`} className="block text-sm font-semibold text-black/80 mb-2">
            Correo electrónico *
          </label>
          <input
            type="email"
            id={`discount-email-${product.id}`}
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
          <label htmlFor={`discount-name-${product.id}`} className="block text-sm font-semibold text-black/80 mb-2">
            Nombre *
          </label>
          <input
            type="text"
            id={`discount-name-${product.id}`}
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
          <label htmlFor={`discount-price-${product.id}`} className="block text-sm font-semibold text-black/80 mb-2">
            Precio dispuesto a pagar *
          </label>
          <div className="relative">
            <span className="absolute left-4 top-1/2 -translate-y-1/2 text-black/60 font-medium">$</span>
            <input
              type="number"
              id={`discount-price-${product.id}`}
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

        {/* Actions */}
        <div className="flex gap-3 pt-2">
          <button
            type="button"
            onClick={handleClose}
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
    </>
  );
};
