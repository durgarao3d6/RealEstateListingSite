import type { NextConfig } from "next";
const config: NextConfig = {
  experimental: { cpus: 2 },
  async rewrites() {
    return [
      {
        source: "/events/:action(allow|withdraw|record|share)",
        destination: "http://127.0.0.1:5101/events/:action",
      },
      {
        source: "/requests/:action(form|submit)",
        destination: "http://127.0.0.1:5100/requests/:action",
      },
    ];
  },
};
export default config;
