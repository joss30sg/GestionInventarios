import axios, { AxiosError, AxiosInstance, InternalAxiosRequestConfig } from 'axios';
import { API_CONFIG } from '../constants';
import { getAccessToken, refreshSession } from './session';

const API_BASE_URL = `${API_CONFIG.baseURL}/api`;

let apiInstance: AxiosInstance;

type RetriableConfig = InternalAxiosRequestConfig & { _retried?: boolean };

const createApiInstance = () => {
  apiInstance = axios.create({
    baseURL: API_BASE_URL,
    headers: { 'Content-Type': 'application/json' },
    withCredentials: true,
  });

  apiInstance.interceptors.request.use((config) => {
    const token = getAccessToken();
    if (token) {
      config.headers['Authorization'] = `Bearer ${token}`;
    }
    return config;
  });

  // Si el token de acceso venció, se renueva una vez con la cookie de refresco y se repite la petición
  apiInstance.interceptors.response.use(
    response => response,
    async (error: AxiosError) => {
      const config = error.config as RetriableConfig | undefined;
      if (error.response?.status === 401 && config && !config._retried) {
        config._retried = true;
        const session = await refreshSession();
        if (session) {
          return apiInstance(config);
        }
      }
      return Promise.reject(error);
    }
  );

  return apiInstance;
};

export const getApi = () => {
  if (!apiInstance) {
    createApiInstance();
  }
  return apiInstance;
};

export interface MovementQuery {
  productId?: number;
  movementType?: string;
  page?: number;
  pageSize?: number;
}

export const inventoryApi = {
  getAll: () => getApi().get('/v1/inventory'),
  getInventory: (productId: number) =>
    getApi().get(`/v1/inventory/products/${productId}`),
  getAvailable: (productId: number) =>
    getApi().get(`/v1/inventory/products/${productId}/available`),
  getAlerts: () => getApi().get('/v1/inventory/alerts'),
  getMovements: (params?: MovementQuery) =>
    getApi().get('/v1/inventory/movements', { params }),
  adjustInventory: (data: { productId: number; newQuantity: number; expectedQuantity?: number; reason: string; notes?: string }) =>
    getApi().post('/v1/inventory/adjustments', data),
};

export const productsApi = {
  getAll: () => getApi().get('/products'),
  getById: (id: number) => getApi().get(`/products/${id}`),
  create: (data: { name: string; description: string; price: number; quantity: number; category: string }) =>
    getApi().post('/products', data),
  update: (id: number, data: { name: string; description: string; price: number; quantity: number; category: string }) =>
    getApi().put(`/products/${id}`, data),
  delete: (id: number) => getApi().delete(`/products/${id}`),
};
