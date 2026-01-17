import React from 'react';
import { createRoot } from 'react-dom/client';
import { MyRequestsView } from '../components/widgets/MyRequestsView';
import '../index.css';
import './product-requests.css';

// Widget entry point for product requests
// This widget receives data from ChatGPT via structuredContent
const container = document.getElementById('root');
if (container) {
  const root = createRoot(container);
  root.render(
    <React.StrictMode>
      <MyRequestsView onBack={() => {}} />
    </React.StrictMode>
  );
}
