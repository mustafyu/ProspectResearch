# =====================================================================================================
# Docker image for the website (Next.js). Used by docker-compose.yml (from the repository root). Vercel
# doesn't use it: Vercel builds the site itself.
#
# Three stages: install packages, build the site, then a small image with only what `node server.js` needs
# (Next.js "standalone" output, switched on by NEXT_OUTPUT below; see next.config.ts).
#
#   docker build -t prospectresearch-web --build-arg API_URL=http://api:8080 web
# =====================================================================================================

# The same major Node.js version as on the development PC. "slim" = Debian without extras (not Alpine, whose
# different C library some of Next.js's native build tools don't like).
FROM node:24-bookworm-slim AS deps
WORKDIR /app
# Only the package lists first, so Docker reuses this step until they change. `npm ci` installs exactly
# what package-lock.json says.
COPY package.json package-lock.json ./
RUN npm ci

FROM node:24-bookworm-slim AS build
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
# Where the C# API is, seen from inside Docker (the service name in docker-compose.yml). It must be given
# here, at BUILD time: Next.js writes the /api forwarding (next.config.ts) into the build.
ARG API_URL=http://api:8080
ENV API_URL=$API_URL \
    NEXT_OUTPUT=standalone \
    NEXT_TELEMETRY_DISABLED=1
RUN npm run build

FROM node:24-bookworm-slim AS runtime
WORKDIR /app
ENV NODE_ENV=production \
    NEXT_TELEMETRY_DISABLED=1 \
    PORT=3000 \
    HOSTNAME=0.0.0.0
# The standalone server, plus the static files and public/ it doesn't copy by itself (Next.js docs: "output").
COPY --from=build --chown=node:node /app/.next/standalone ./
COPY --from=build --chown=node:node /app/.next/static ./.next/static
COPY --from=build --chown=node:node /app/public ./public
# Never run as root: "node" is the non-root user in Node's images.
USER node
EXPOSE 3000
CMD ["node", "server.js"]
