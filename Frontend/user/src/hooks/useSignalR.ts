import { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import { buildHubUrl } from '../api/apiConfig';
import { AUTH_CHANGED_EVENT, getAccessToken } from '../utils/authSession';

export const useSignalR = () => {
  const [token, setToken] = useState<string | null>(() => getAccessToken());
  const [connection, setConnection] = useState<signalR.HubConnection | null>(null);

  useEffect(() => {
    const syncToken = () => {
      setToken(getAccessToken());
    };
    window.addEventListener('storage', syncToken);
    window.addEventListener(AUTH_CHANGED_EVENT, syncToken);
    return () => {
      window.removeEventListener('storage', syncToken);
      window.removeEventListener(AUTH_CHANGED_EVENT, syncToken);
    };
  }, []);

  useEffect(() => {
    if (!token) {
      return;
    }

    let cancelled = false;
    const newConnection = new signalR.HubConnectionBuilder()
      .withUrl(buildHubUrl('/hubs/notification'), {
        accessTokenFactory: () => getAccessToken() || '',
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
