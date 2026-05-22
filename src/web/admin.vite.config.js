import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import process from "node:process";
import { fileURLToPath, URL } from "node:url";

const apiGatewayUrl = process.env.VITE_API_GATEWAY_URL || "http://localhost:5042";
const mapServiceUrl = process.env.VITE_MAP_API_PROXY_URL || process.env.VITE_MAP_API_BASE_URL || "http://localhost:5105";

export default defineConfig({
  root: fileURLToPath(new URL("./admin", import.meta.url)),
  plugins: [react()],
  appType: "spa",
  cacheDir: "node_modules/.vite-admin",
  optimizeDeps: {
    include: ["leaflet"],
  },
  resolve: {
    alias: {
      "@src": fileURLToPath(new URL("./src", import.meta.url)),
    },
  },
  server: {
    proxy: {
      "/api/map": {
        target: mapServiceUrl,
        changeOrigin: true,
      },
      "/api": {
        target: apiGatewayUrl,
        changeOrigin: true,
      },
    },
  },
});
