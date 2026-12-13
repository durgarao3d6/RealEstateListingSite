import { defineConfig } from "vite";
const server = {
  host: "127.0.0.1",
  port: 5173,
  strictPort: true,
  cors: false,
  proxy: { "/staff-api": "http://127.0.0.1:5100" },
};
export default defineConfig({ base: "/staff/", server, preview: server });
