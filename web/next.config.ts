import type { NextConfig } from "next";

// Where the C# API runs (see web/.env.example). Read when the website starts, on the server only:
// the browser never sees this address.
const apiUrl = process.env.API_URL ?? "http://localhost:5080";

const nextConfig: NextConfig = {
  // Only in the Docker image (web/Dockerfile sets NEXT_OUTPUT=standalone): a small self-contained server
  // (`node server.js`) instead of the whole node_modules. Vercel and `npm run dev` never set it, so for them
  // nothing changes.
  output: process.env.NEXT_OUTPUT === "standalone" ? "standalone" : undefined,
  cacheComponents: true,
  partialPrefetching: true,

  // The website forwards every /api/... request to the C# API. To the browser it all looks like
  // one site (localhost:3000), so the login cookie belongs to the website and no CORS is needed.
  rewrites() {
    return [{ source: "/api/:path*", destination: `${apiUrl}/api/:path*` }];
  },

  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default nextConfig;
