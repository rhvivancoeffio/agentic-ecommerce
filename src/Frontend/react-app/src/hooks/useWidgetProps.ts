import { useSyncExternalStore } from "react";
import { SET_GLOBALS_EVENT_TYPE, SetGlobalsEvent } from "./types";
import type { UnknownObject } from "./types";

/**
 * Hook para obtener las props del widget desde window.openai.toolOutput.structuredContent
 * Basado en el ejemplo oficial de OpenAI Apps SDK Examples
 * 
 * Usa useSyncExternalStore para detectar cambios tanto en eventos como en polling
 * para asegurar que detecta actualizaciones de toolOutput
 */
export function useWidgetProps<T extends UnknownObject>(
  defaultState?: T | (() => T)
): T | null {
  // Usar useSyncExternalStore para suscribirse a cambios en toolOutput
  const toolOutput = useSyncExternalStore(
    (onChange) => {
      if (typeof window === "undefined") {
        return () => {};
      }

      // Escuchar eventos SET_GLOBALS_EVENT_TYPE
      const handleSetGlobal = (event: SetGlobalsEvent) => {
        if (event.detail.globals.toolOutput !== undefined) {
          onChange();
        }
      };

      window.addEventListener(SET_GLOBALS_EVENT_TYPE, handleSetGlobal, {
        passive: true,
      });

      // También hacer polling para detectar cambios directos en window.openai.toolOutput
      // que no disparan el evento
      let lastToolOutput: any = null;
      const checkForUpdates = () => {
        const currentToolOutput = (window as any).openai?.toolOutput;
        
        // Comparar por referencia primero (más rápido)
        if (currentToolOutput !== lastToolOutput) {
          // Si ambos son objetos, comparar contenido
          if (currentToolOutput && lastToolOutput && 
              typeof currentToolOutput === 'object' && 
              typeof lastToolOutput === 'object') {
            try {
              const currentStr = JSON.stringify(currentToolOutput);
              const lastStr = JSON.stringify(lastToolOutput);
              
              if (currentStr !== lastStr) {
                lastToolOutput = currentToolOutput;
                onChange();
              }
            } catch (e) {
              // Si falla la serialización, usar comparación de referencia
              lastToolOutput = currentToolOutput;
              onChange();
            }
          } else {
            lastToolOutput = currentToolOutput;
            onChange();
          }
        }
      };
      
      // Polling cada 300ms para detectar cambios
      const intervalId = setInterval(checkForUpdates, 300);
      
      // Verificar inmediatamente
      checkForUpdates();

      return () => {
        window.removeEventListener(SET_GLOBALS_EVENT_TYPE, handleSetGlobal);
        clearInterval(intervalId);
      };
    },
    // Snapshot function: obtener el valor actual
    () => {
      if (typeof window === "undefined") return null;
      return (window as any).openai?.toolOutput ?? null;
    },
    // Server snapshot (igual que client para SSR)
    () => null
  );
  
  // Si toolOutput tiene structuredContent, extraerlo
  if (toolOutput && typeof toolOutput === 'object' && 'structuredContent' in toolOutput) {
    const structuredContent = (toolOutput as { structuredContent?: T }).structuredContent;
    if (structuredContent) {
      return structuredContent;
    }
  }
  
  // Si toolOutput es directamente el tipo T, retornarlo
  const props = toolOutput as T | null;

  const fallback =
    typeof defaultState === "function"
      ? (defaultState as () => T | null)()
      : defaultState ?? null;

  return props ?? fallback;
}
