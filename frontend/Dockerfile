FROM node:20-alpine AS build
WORKDIR /app

ARG NUXT_PUBLIC_API_BASE=http://localhost:5081/api
ARG NUXT_PUBLIC_ASSET_BASE=http://localhost:5081
ARG NUXT_PUBLIC_WEB_PUSH_VAPID_PUBLIC_KEY
ARG NODE_OPTIONS=--max-old-space-size=2048
ENV NUXT_PUBLIC_API_BASE=$NUXT_PUBLIC_API_BASE
ENV NUXT_PUBLIC_ASSET_BASE=$NUXT_PUBLIC_ASSET_BASE
ENV NUXT_PUBLIC_WEB_PUSH_VAPID_PUBLIC_KEY=$NUXT_PUBLIC_WEB_PUSH_VAPID_PUBLIC_KEY
ENV NODE_OPTIONS=$NODE_OPTIONS

COPY package*.json ./
RUN npm ci

COPY . ./
RUN npm run generate

FROM nginx:1.27-alpine AS runtime

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/.output/public /usr/share/nginx/html

EXPOSE 3000
