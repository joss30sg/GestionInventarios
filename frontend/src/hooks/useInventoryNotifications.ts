import { useState, useEffect, useCallback } from 'react';
import * as signalR from '@microsoft/signalr';
import axios from 'axios';
import { API_CONFIG } from '../constants';
import { getAccessToken } from '../services/session';

interface Notification {
  id: string;
  productId: number;
  productName: string;
  currentQuantity: number;
  thresholdQuantity: number;
  category: string;
  alertTime: string;
  severity: 'Warning' | 'Critical';
}

interface UseInventoryNotificationsReturn {
  notifications: Notification[];
  isConnected: boolean;
  connectionError: string | null;
  dismissNotification: (id: string) => void;
  clearAllNotifications: () => void;
}

let connection: signalR.HubConnection | null = null;

export function useInventoryNotifications(enabled: boolean = false): UseInventoryNotificationsReturn {
  const [notifications, setNotifications] = useState<Notification[]>([]);
  const [isConnected, setIsConnected] = useState(false);
  const [connectionError, setConnectionError] = useState<string | null>(null);

  // Cargar alertas existentes desde la API solo cuando el usuario admin está autenticado
  useEffect(() => {
    if (!enabled) return;
    const loadExistingAlerts = async () => {
      try {
        const token = getAccessToken();
        if (!token) return;
        const resp = await axios.get(`${API_CONFIG.baseURL}/api/notifications/low-stock`, {
          headers: { Authorization: `Bearer ${token}` },
        });
        if (resp.data?.success && resp.data?.data?.length > 0) {
          const existing: Notification[] = resp.data.data.map((alert: any) => ({
            id: `existing-${alert.productId}-${Date.now()}`,
            productId: alert.productId,
            productName: alert.productName,
            currentQuantity: alert.currentQuantity,
            thresholdQuantity: alert.thresholdQuantity,
            category: alert.category,
            alertTime: alert.alertTime || new Date().toISOString(),
            severity: alert.severity || (alert.currentQuantity === 0 ? 'Critical' : 'Warning'),
          }));
          setNotifications(existing);
        }
      } catch (err) {
        console.log('[NOTIFICATIONS] No se pudieron cargar alertas existentes');
      }
    };
    loadExistingAlerts();
  }, [enabled]);

  useEffect(() => {
    const initializeConnection = async () => {
      try {
        if (!connection) {
          // Crear conexión a SignalR
          connection = new signalR.HubConnectionBuilder()
            .withUrl(`${API_CONFIG.baseURL}/hubs/inventory-notifications`, {
              withCredentials: true,
              accessTokenFactory: () => {
                const token = getAccessToken();
                return token || '';
              },
            })
            .withAutomaticReconnect([0, 2000, 5000, 10000])
            .configureLogging(signalR.LogLevel.Information)
            .build();

          // Escuchar el evento de alertas de stock bajo
          connection.on('LowStockAlert', (alert: any) => {
            console.log('[NOTIFICATION] Alerta recibida:', alert);
            
            const notification: Notification = {
              id: `${Date.now()}-${Math.random()}`,
              productId: alert.productId,
              productName: alert.productName,
              currentQuantity: alert.currentQuantity,
              thresholdQuantity: alert.thresholdQuantity,
              category: alert.category,
              alertTime: alert.alertTime || new Date().toISOString(),
              severity: alert.severity || (alert.currentQuantity === 0 ? 'Critical' : 'Warning'),
            };

            setNotifications(prev => [...prev, notification]);
          });

          // Confirmar registro de notificaciones
          connection.on('RegistrationSuccess', (data: any) => {
            console.log('[SIGNALR] Registro exitoso:', data);
          });

          // Manejar desconexión
          connection.onreconnecting(error => {
            console.log('[SIGNALR] Intentando reconectar...', error?.message);
            setIsConnected(false);
          });

          connection.onreconnected(connectionId => {
            console.log('[SIGNALR] Reconectado:', connectionId);
            setIsConnected(true);
            setConnectionError(null);
          });
        }

        // Iniciar conexión
        if (!isConnected && connection?.state === signalR.HubConnectionState.Disconnected) {
          await connection.start();
          console.log('[SIGNALR] Conectado al hub de notificaciones');
          setIsConnected(true);
          setConnectionError(null);

          // El servidor asigna el grupo según el rol del token
          await connection.invoke('RegisterForNotifications');
        }
      } catch (error: any) {
        console.error('[SIGNALR] Error de conexión:', error?.message);
        setConnectionError(error?.message || 'Error al conectar con el servidor');
        setIsConnected(false);
      }
    };

    initializeConnection();

    return () => {
      // Limpiar la conexión cuando el componente se desmonta
      if (connection && connection.state === signalR.HubConnectionState.Connected) {
        connection.stop().catch(err => console.error('[SIGNALR] Error al desconectar:', err));
      }
    };
  }, []);

  const dismissNotification = useCallback((id: string) => {
    setNotifications(prev => prev.filter(n => n.id !== id));
  }, []);

  const clearAllNotifications = useCallback(() => {
    setNotifications([]);
  }, []);

  return {
    notifications,
    isConnected,
    connectionError,
    dismissNotification,
    clearAllNotifications,
  };
}
