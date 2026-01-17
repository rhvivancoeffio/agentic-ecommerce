import { useCallback, useEffect, useState, type SetStateAction } from "react";
import { useOpenAiGlobal } from "./useOpenAiGlobal";
import type { UnknownObject } from "./types";

/**
 * Hook para sincronizar el estado del widget con window.openai.widgetState
 * Permite persistir el estado del widget entre re-renderizados
 * Basado en el ejemplo oficial de OpenAI Apps SDK Examples
 */
export function useWidgetState<T extends UnknownObject>(
  defaultState: T | (() => T)
): readonly [T, (state: SetStateAction<T>) => void];
export function useWidgetState<T extends UnknownObject>(
  defaultState?: T | (() => T | null) | null
): readonly [T | null, (state: SetStateAction<T | null>) => void];
export function useWidgetState<T extends UnknownObject>(
  defaultState?: T | (() => T | null) | null
): readonly [T | null, (state: SetStateAction<T | null>) => void] {
  const widgetStateFromWindow = useOpenAiGlobal("widgetState") as T;

  const [widgetState, _setWidgetState] = useState<T | null>(() => {
    if (widgetStateFromWindow != null) {
      return widgetStateFromWindow;
    }

    return typeof defaultState === "function"
      ? defaultState()
      : defaultState ?? null;
  });

  useEffect(() => {
    _setWidgetState(widgetStateFromWindow);
  }, [widgetStateFromWindow]);

  const setWidgetState = useCallback(
    (state: SetStateAction<T | null>) => {
      _setWidgetState((prevState) => {
        const newState = typeof state === "function" ? state(prevState) : state;

        if (newState != null && typeof window !== "undefined" && window.openai?.setWidgetState) {
          try {
            void window.openai.setWidgetState(newState);
          } catch (error) {
            // Silently fail if method is not available
            console.debug('setWidgetState not available:', error);
          }
        }

        return newState;
      });
    },
    []
  );

  return [widgetState, setWidgetState] as const;
}
