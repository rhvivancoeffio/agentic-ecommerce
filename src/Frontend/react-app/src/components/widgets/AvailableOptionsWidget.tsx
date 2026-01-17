import React, { useState } from 'react';

type WidgetContext = 'catalog' | 'requests';

interface AvailableOptionsWidgetProps {
  context: WidgetContext;
}

interface Option {
  id: string;
  label: string;
  prompt: string;
  isPrimary?: boolean;
}

const catalogOptions: Option[] = [
  {
    id: 'discount',
    label: 'Solicitar descuento',
    prompt: 'Quiero solicitar un descuento',
    isPrimary: true
  },
  {
    id: 'requests',
    label: 'Mis solicitudes',
    prompt: 'Ver mis solicitudes'
  },
  {
    id: 'continue',
    label: 'Seguir comprando',
    prompt: 'Ver más productos'
  }
];

const requestsOptions: Option[] = [
  {
    id: 'catalog',
    label: 'Volver al catálogo',
    prompt: 'Ver catálogo de productos',
    isPrimary: true
  },
  {
    id: 'new-request',
    label: 'Crear nueva solicitud',
    prompt: 'Quiero solicitar un descuento'
  },
  {
    id: 'more-products',
    label: 'Ver más productos',
    prompt: 'Ver más productos'
  }
];

/**
 * AvailableOptionsWidget - Componente para mostrar opciones disponibles según el contexto
 * 
 * Muestra diferentes opciones dependiendo del widget actual:
 * - catalog: Opciones relacionadas con el catálogo (solicitar descuento, ver solicitudes, seguir comprando)
 * - requests: Opciones relacionadas con las solicitudes (volver al catálogo, crear nueva solicitud, ver más productos)
 */
export const AvailableOptionsWidget: React.FC<AvailableOptionsWidgetProps> = ({ context }) => {
  const [selectedOption, setSelectedOption] = useState<string | null>(null);

  const options = context === 'catalog' ? catalogOptions : requestsOptions;
  const title = context === 'catalog' 
    ? '¿Qué te gustaría hacer ahora?'
    : '¿Qué te gustaría hacer ahora?';

  const handleButtonClick = (option: Option) => {
    setSelectedOption(option.id);
    // Intentar enviar mensaje cuando el usuario hace click
    if (typeof window !== 'undefined' && (window as any).openai?.sendFollowUpMessage) {
      try {
        (window as any).openai.sendFollowUpMessage({
          prompt: option.prompt
        });
      } catch (error) {
        console.error('[AvailableOptionsWidget] Error sending message:', error);
      }
    }
  };

  return (
    <div className="w-full px-5 py-4 border-b border-black/10 bg-white">
      <div className="w-full">
        <h2 className="text-base font-bold text-black mb-3">{title}</h2>
        <div className="flex flex-wrap gap-2.5">
          {options.map((option) => {
            const isSelected = selectedOption === option.id;
            const isPrimary = option.isPrimary ?? false;

            if (isPrimary) {
              return (
                <button
                  key={option.id}
                  onClick={() => handleButtonClick(option)}
                  className={`px-4 py-2 text-sm font-semibold rounded-lg transition-all active:scale-[0.98] ${
                    isSelected
                      ? 'bg-black text-white shadow-md ring-2 ring-black/20'
                      : 'bg-black text-white hover:bg-black/90 shadow-sm hover:shadow-md'
                  }`}
                >
                  {option.label}
                </button>
              );
            } else {
              return (
                <button
                  key={option.id}
                  onClick={() => handleButtonClick(option)}
                  className={`px-4 py-2 text-sm font-semibold border-2 rounded-lg transition-all active:scale-[0.98] ${
                    isSelected
                      ? 'border-black bg-black/[0.05] text-black ring-2 ring-black/10'
                      : 'border-black/15 bg-white text-black hover:bg-black/[0.02] hover:border-black/30'
                  }`}
                >
                  {option.label}
                </button>
              );
            }
          })}
        </div>
      </div>
    </div>
  );
};
