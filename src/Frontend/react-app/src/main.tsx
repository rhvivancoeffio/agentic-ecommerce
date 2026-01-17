// Initialize window.openai IMMEDIATELY before any imports
// This ensures methods are available before Apps SDK UI components try to use them
if (typeof window !== 'undefined') {
  // Create a safe async method wrapper
  const createSafeAsyncMethod = (name: string) => {
    return async (...args: any[]) => {
      try {
        const realMethod = (window as any).openai?.[name];
        if (realMethod && typeof realMethod === 'function') {
          return await realMethod(...args);
        }
        return Promise.resolve();
      } catch (error) {
        // Silently fail
        return Promise.resolve();
      }
    };
  };

  const createSafeMethod = (name: string) => {
    return (...args: any[]) => {
      try {
        const realMethod = (window as any).openai?.[name];
        if (realMethod && typeof realMethod === 'function') {
          return realMethod(...args);
        }
        return;
      } catch (error) {
        // Silently fail
        return;
      }
    };
  };

  // Initialize or get existing openai object
  if (!(window as any).openai) {
    (window as any).openai = {};
  }
  
  const openai = (window as any).openai;
  
  // Define methods using Object.defineProperty to make them non-configurable initially
  // This ensures they exist before any component tries to access them
  const methods = {
    setWidgetState: createSafeAsyncMethod('setWidgetState'),
    setWidgetData: createSafeAsyncMethod('setWidgetData'),
    setWidgetView: createSafeAsyncMethod('setWidgetView'),
    notifyIntrinsicHeight: createSafeMethod('notifyIntrinsicHeight'),
    notifyBackgroundColor: createSafeMethod('notifyBackgroundColor'),
  };

  // Set methods if they don't exist, or make them configurable so ChatGPT can override
  Object.keys(methods).forEach((key) => {
    if (!openai[key]) {
      Object.defineProperty(openai, key, {
        value: methods[key as keyof typeof methods],
        writable: true,
        configurable: true,
        enumerable: true,
      });
    }
  });
}

import React from 'react';
import ReactDOM from 'react-dom/client';
import App from './App';
import './index.css';

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>,
);
