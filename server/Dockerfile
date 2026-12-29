# syntax=docker/dockerfile:1

# Build the Go match handler against the same Nakama version as the server.
FROM heroiclabs/nakama-pluginbuilder:3.16.0 AS plugin-builder

ENV GO111MODULE=on
ENV CGO_ENABLED=1

WORKDIR /backend
COPY go-plugin/go.mod go-plugin/go.sum ./
RUN go mod download
COPY go-plugin/main.go ./

RUN go build --trimpath --buildmode=plugin -o /backend/stellaris.so

FROM heroiclabs/nakama:3.16.0

COPY --from=plugin-builder /backend/stellaris.so /nakama/data/modules/stellaris.so
COPY local.yml /nakama/data/local.yml

# The upstream image entrypoint runs Nakama. docker-compose.yml overrides it
# to run migrations before starting the server.
