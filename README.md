# Distributed Vehicle & Home IoT Platform

A production-grade IoT platform demonstrating full-stack engineering from embedded firmware to cloud-ready containerized services. Built for real-world use in a 1992 Geo Tracker, expandable to home automation.

![Architecture](docs/architecture.png)

---

## 🎯 What This Project Demonstrates

| Domain | Technologies |
|--------|-------------|
| **Embedded Systems** | ESP32/ESP8266, ESP-NOW mesh, PlatformIO, C++ |
| **Edge Computing** | Raspberry Pi, Docker, MQTT, Node-RED |
| **Modern .NET** | .NET 8, Blazor WebAssembly, SignalR, Minimal APIs |
| **IoT Protocols** | ESP-NOW, MQTT, WebSockets, RS232/NMEA |
| **Data Engineering** | TimescaleDB, time-series analytics, Grafana |
| **DevOps** | Docker Compose, GitHub Actions, OTA updates |

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                              SENSOR LAYER                                    │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐     │
│  │   Temp Node  │  │   RPM Node   │  │   GPS Node   │  │  Relay Node  │     │
│  │   ESP8266    │  │   ESP8266    │  │   ESP8266    │  │   ESP8266    │     │
│  │   DS18B20    │  │  Ign. Coil   │  │ RS232 + MAX  │  │   8ch Relay  │     │
│  └──────┬───────┘  └──────┬───────┘  └──────┬───────┘  └──────┬───────┘     │
│         │                 │                 │                 │              │
│         └────────────────┼─────────────────┼─────────────────┘              │
│                          │   ESP-NOW       │                                 │
│                          ▼                 ▼                                 │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                      GATEWAY NODE (ESP32)                             │   │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │   │
│  │  │  ESP-NOW    │  │   MQTT      │  │ WebSocket   │  │  Display    │  │   │
│  │  │  Receiver   │──│   Client    │──│   Server    │──│  (Optional) │  │   │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └─────────────┘  │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────────┘
                                       │
                                       │ MQTT / WiFi
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                         EDGE SERVICES (Docker on Pi)                         │
│                                                                              │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐         │
│  │  Mosquitto  │  │  Node-RED   │  │  .NET 8 API │  │ TimescaleDB │         │
│  │  MQTT       │◄─│  Automation │◄─│  + SignalR  │──│  Time-Series│         │
│  │  Broker     │  │  Flows      │  │  Backend    │  │  Database   │         │
│  └─────────────┘  └─────────────┘  └──────┬──────┘  └─────────────┘         │
│                                           │                                  │
│  ┌─────────────┐  ┌─────────────┐         │                                  │
│  │  Grafana    │  │  Blazor     │◄────────┘                                  │
│  │  Dashboards │  │  WASM UI    │                                            │
│  └─────────────┘  └─────────────┘                                            │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
                                       │
                                       │ HTTP/WebSocket
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                              CLIENT LAYER                                    │
│      📱 Mobile Browser    💻 Desktop Browser    📺 7" ESP32 Display         │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 📁 Repository Structure

```
geo-tracker-iot/
│
├── 📁 firmware/                      # Embedded code (PlatformIO)
│   ├── 📁 gateway/                   # ESP32 gateway firmware
│   │   ├── src/
│   │   │   ├── main.cpp
│   │   │   ├── espnow_handler.cpp
│   │   │   ├── mqtt_bridge.cpp
│   │   │   ├── websocket_server.cpp
│   │   │   └── display.cpp           # Conditional compilation
│   │   ├── include/
│   │   │   ├── config.h
│   │   │   ├── board_defs.h          # Pin mappings per board
│   │   │   └── secrets.h.example
│   │   └── platformio.ini
│   │
│   ├── 📁 sensor-node/               # Generic sensor node firmware
│   │   ├── src/
│   │   │   ├── main.cpp
│   │   │   ├── sensors/
│   │   │   │   ├── temperature.cpp
│   │   │   │   ├── rpm.cpp
│   │   │   │   └── voltage.cpp
│   │   │   └── espnow_tx.cpp
│   │   └── platformio.ini
│   │
│   ├── 📁 gps-node/                  # RS232 GPS node firmware
│   │   ├── src/
│   │   │   ├── main.cpp
│   │   │   ├── nmea_parser.cpp
│   │   │   └── espnow_tx.cpp
│   │   └── platformio.ini
│   │
│   ├── 📁 relay-node/                # Relay/actuator node firmware
│   │   ├── src/
│   │   │   ├── main.cpp
│   │   │   ├── relay_controller.cpp
│   │   │   └── espnow_rx.cpp
│   │   └── platformio.ini
│   │
│   └── 📁 shared/                    # Shared libraries across firmware
│       ├── espnow_protocol/
│       │   ├── protocol.h            # Message structures
│       │   └── protocol.cpp
│       └── board_abstraction/
│           └── boards.h
│
├── 📁 edge/                          # Docker services for Pi
│   ├── docker-compose.yml
│   ├── docker-compose.dev.yml
│   │
│   ├── 📁 api/                       # .NET 8 backend
│   │   ├── Dockerfile
│   │   ├── VehicleIoT.Api/
│   │   │   ├── Program.cs
│   │   │   ├── Hubs/
│   │   │   │   └── TelemetryHub.cs   # SignalR hub
│   │   │   ├── Services/
│   │   │   │   ├── MqttService.cs
│   │   │   │   └── TelemetryService.cs
│   │   │   ├── Models/
│   │   │   │   ├── SensorReading.cs
│   │   │   │   └── VehicleState.cs
│   │   │   └── Endpoints/
│   │   │       ├── SensorEndpoints.cs
│   │   │       └── CommandEndpoints.cs
│   │   └── VehicleIoT.Api.sln
│   │
│   ├── 📁 webapp/                    # Blazor WebAssembly frontend
│   │   ├── Dockerfile
│   │   ├── VehicleIoT.Web/
│   │   │   ├── Program.cs
│   │   │   ├── Pages/
│   │   │   │   ├── Dashboard.razor
│   │   │   │   ├── Sensors.razor
│   │   │   │   ├── Controls.razor
│   │   │   │   └── GPS.razor
│   │   │   ├── Components/
│   │   │   │   ├── Gauge.razor
│   │   │   │   ├── TempDisplay.razor
│   │   │   │   └── RelaySwitch.razor
│   │   │   ├── Services/
│   │   │   │   └── TelemetryClient.cs
│   │   │   └── wwwroot/
│   │   │       └── css/
│   │   └── VehicleIoT.Web.sln
│   │
│   ├── 📁 nodered/                   # Node-RED config and flows
│   │   ├── Dockerfile
│   │   ├── settings.js
│   │   └── flows/
│   │       ├── vehicle-automation.json
│   │       └── home-automation.json
│   │
│   ├── 📁 mosquitto/                 # MQTT broker config
│   │   ├── mosquitto.conf
│   │   └── acl.conf
│   │
│   ├── 📁 grafana/                   # Grafana dashboards
│   │   ├── provisioning/
│   │   │   ├── datasources/
│   │   │   │   └── timescale.yml
│   │   │   └── dashboards/
│   │   │       └── vehicle.json
│   │   └── dashboards/
│   │       └── vehicle-telemetry.json
│   │
│   └── 📁 db/                        # Database init scripts
│       └── init.sql
│
├── 📁 docs/                          # Documentation
│   ├── architecture.md
│   ├── architecture.png
│   ├── wiring-diagrams/
│   │   ├── gateway.png
│   │   ├── temp-sensor.png
│   │   ├── rpm-sensor.png
│   │   └── gps-node.png
│   ├── mqtt-topics.md
│   ├── espnow-protocol.md
│   └── setup-guide.md
│
├── 📁 hardware/                      # Hardware documentation
│   ├── bill-of-materials.md
│   ├── pcb/                          # KiCad files (if custom PCBs)
│   └── 3d-prints/                    # Enclosure STL files
│
├── 📁 .github/
│   └── workflows/
│       ├── firmware-build.yml        # Build all PlatformIO projects
│       ├── api-build.yml             # Build and push .NET container
│       └── webapp-build.yml          # Build and push Blazor container
│
├── .gitignore
├── LICENSE
└── README.md
```

---

## 🚀 Quick Start

### Prerequisites
- Docker & Docker Compose
- PlatformIO (VS Code extension or CLI)
- .NET 8 SDK (for local development)

### Deploy Edge Services

```bash
cd edge
cp .env.example .env
docker compose up -d
```

Services available at:
- **Blazor Dashboard:** http://localhost:5000
- **Node-RED:** http://localhost:1880
- **Grafana:** http://localhost:3000
- **API:** http://localhost:5001

### Flash Firmware

```bash
# Gateway
cd firmware/gateway
cp include/secrets.h.example include/secrets.h
# Edit secrets.h with your WiFi/MQTT credentials
pio run -t upload

# Sensor nodes
cd firmware/sensor-node
pio run -t upload -e esp8266-temp
```

---

## 📡 MQTT Topic Structure

```
vehicle/
├── sensors/
│   ├── engine/
│   │   ├── rpm              # Engine RPM
│   │   ├── coolant_temp     # Coolant temperature (°F)
│   │   └── voltage          # Battery voltage
│   ├── hvac/
│   │   ├── intake_temp      # AC intake temperature
│   │   └── output_temp      # AC output temperature
│   └── gps/
│       ├── position         # {lat, lon, alt}
│       ├── speed            # Ground speed (mph)
│       └── heading          # Compass heading
├── commands/
│   ├── relay/{id}/set       # Control relays
│   └── lights/set           # RGB light control
└── status/
    ├── gateway              # Gateway heartbeat
    └── nodes/{mac}          # Node health

home/
├── sensors/
│   ├── {room}/temp
│   ├── {room}/humidity
│   └── {room}/motion
└── commands/
    └── {device}/set
```

---

## 📊 ESP-NOW Protocol

```cpp
// Shared message structure (24 bytes)
typedef struct {
    uint8_t   node_type;      // TEMP, RPM, GPS, RELAY, etc.
    uint8_t   node_id;        // Unique node identifier
    uint16_t  sequence;       // Message sequence number
    uint32_t  timestamp;      // millis() at send time
    float     values[4];      // Sensor values (flexible use)
} __attribute__((packed)) SensorMessage;

// Node types
enum NodeType {
    NODE_TEMP     = 0x01,
    NODE_RPM      = 0x02,
    NODE_VOLTAGE  = 0x03,
    NODE_GPS      = 0x04,
    NODE_RELAY    = 0x05,
    NODE_RGB      = 0x06
};
```

---

## 🛠️ Hardware Bill of Materials

| Component | Qty | Purpose | Est. Cost |
|-----------|-----|---------|-----------|
| ESP32-WROOM-32 | 1 | Gateway | $8 |
| ESP32 7" TFT Display | 1 | Gateway + Display (optional) | $45 |
| WeMos D1 Mini | 4+ | Sensor/relay nodes | $3 ea |
| DS18B20 (waterproof) | 3 | Temperature sensors | $3 ea |
| MAX3232 module | 1 | RS232 level shifting | $2 |
| RS232 GPS module | 1 | GPS antenna | $15 |
| 8-channel relay module | 1 | Accessory control | $8 |
| Raspberry Pi 4 (2GB+) | 1 | Edge computing | $45 |
| DC-DC buck converter | 2 | 12V → 5V | $3 ea |

**Estimated Total:** ~$150

---

## 🎯 Roadmap

- [x] Architecture design
- [ ] ESP-NOW protocol implementation
- [ ] Gateway firmware (headless)
- [ ] Gateway firmware (with display)
- [ ] Sensor node firmware
- [ ] GPS node firmware
- [ ] Docker Compose stack
- [ ] .NET 8 API + SignalR
- [ ] Blazor dashboard
- [ ] Node-RED automation flows
- [ ] Grafana dashboards
- [ ] OTA update system
- [ ] Home automation integration
- [ ] CI/CD pipeline

---

## 📄 License

MIT License - See [LICENSE](LICENSE)

---

## 👤 Author

**GitHub:** [@aesebu55](https://github.com/aesebu55)

Built as a personal engineering portfolio project demonstrating end-to-end IoT system design, from embedded firmware to containerized microservices.
