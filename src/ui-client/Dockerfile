FROM node:24-alpine AS build-step

# set working directory
WORKDIR /app

ENV PATH /app/node_modules/.bin:$PATH

# install app dependencies (exact versions from package-lock.json)
COPY . /app
RUN npm ci

# Vite dev server on port 3000, listening on all interfaces (see vite.config.ts)
EXPOSE 3000
CMD [ "npm", "start" ]

#COPY build /app/build
#COPY nginx.conf /app

#FROM nginx:1.17.1-alpine
#EXPOSE 8080
#COPY --from=build-step /app/build /usr/share/nginx/html
#COPY --from=build-step /app/nginx.conf /etc/nginx/conf.d/default.conf
#CMD [ "nginx", "-g", "daemon off;" ]