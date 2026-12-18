import { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';

export const useSignalR = () => {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('token'));
  const [connection, setConnection] = useState<signalR.HubConnection | null>(null);

  useEffect(() => {
    const syncToken = () => {
      setToken(localStorage.getItem('token'));
    };
    window.addEventListener('storage', syncToken);
    window.addEventListener('auth-changed', syncToken);
    return () => {
      window.removeEventListener('storage', syncToken);
      window.removeEventListener('auth-changed', syncToken);
    };
  }, []);

  useEffect(() => {
    if (!token) {
      return;
    }

    let cancelled = false;
    const newConnection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/notification', {
        accessTokenFactory: () => localStorage.getItem('token') || '',
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    newConnection
      .start()
      .then(() => {
        if (cancelled) {
          void newConnection.stop();
          return;
        }
        setConnection(newConnection);
      })
      .catch((err) => {
        if (!cancelled) {
          console.error('SignalR Connection Error: ', err);
        }
      });

    return () => {
      cancelled = true;
      void newConnection.stop();
    };
  }, [token]);

  return token ? connection : null;
};
