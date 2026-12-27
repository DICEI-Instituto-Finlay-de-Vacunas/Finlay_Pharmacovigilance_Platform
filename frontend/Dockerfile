# Builds the web app and serves it with Caddy, together with the API under /api,
# so that the browser only ever talks to one domain.
FROM node:22-alpine AS builder
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY . .
# Same domain as the page. The captcha key is public; empty means "no captcha service".
ARG VITE_FRIENDLYCAPTCHA_SITE_KEY=
# Shown on every page of a pilot, e.g. "PILOTO · Datos inventados". Empty means no notice.
ARG VITE_PILOT_NOTICE=
ENV VITE_API_BASE_URL=/api \
    VITE_FRIENDLYCAPTCHA_SITE_KEY=$VITE_FRIENDLYCAPTCHA_SITE_KEY \
    VITE_PILOT_NOTICE=$VITE_PILOT_NOTICE
RUN npm run build

FROM caddy:2-alpine
# Security fixes that came out after the image.
RUN apk upgrade --no-cache
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=builder /app/dist /srv
EXPOSE 80 443
