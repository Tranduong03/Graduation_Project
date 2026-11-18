import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@mantine/core/styles.css';
import './index.css'
import './i18n'
import App from './App.tsx'
import { GoogleOAuthProvider } from '@react-oauth/google';
import Preloader from './components/common/Preloader';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { publicService } from './services/publicService';
import { MantineProvider } from '@mantine/core';
import { ToastProvider } from './context/ToastContext';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      refetchOnWindowFocus: false,
      staleTime: 1000 * 60 * 5, // 5 minutes
    },
  },
});

// Preload active sport categories during application initialization
queryClient.prefetchQuery({
  queryKey: ['sportCategories'],
  queryFn: () => publicService.getSportCategories().then(res => {
    const list = (res || []) as any[];
    return list.filter((cat: any) => cat.status === true || cat.status === undefined);
  }),
});

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <MantineProvider>
        <ToastProvider>
          <GoogleOAuthProvider clientId={import.meta.env.VITE_GOOGLE_CLIENT_ID || 'YOUR_GOOGLE_CLIENT_ID'}>
            <Preloader />
            <App />
          </GoogleOAuthProvider>
        </ToastProvider>
      </MantineProvider>
    </QueryClientProvider>
  </StrictMode>,
)
