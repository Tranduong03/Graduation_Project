import axios from "axios";

const apiClient = axios.create({
  baseURL: "/api/backend",
  headers: {
    "Content-Type": "application/json",
  },
  withCredentials: true,
});

apiClient.interceptors.response.use(
  (response) => response.data,
  (error) => {
    if (
      typeof window !== "undefined" &&
      error.response?.status === 401 &&
      !window.location.pathname.startsWith("/auth/")
    ) {
      window.location.href = "/auth/v1/login";
    }
    return Promise.reject(error);
  },
);

export default apiClient;
