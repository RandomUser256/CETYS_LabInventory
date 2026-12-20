FROM node:24-alpine AS build
WORKDIR /src

COPY CETYS.LabInventory.Front/package*.json ./
RUN npm ci

COPY CETYS.LabInventory.Front/ ./
RUN npm run build

FROM caddy:2-alpine
COPY --from=build /src/dist /srv
