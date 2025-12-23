/**
 * ===========================================
 * ESP-NOW Protocol Definitions
 * Geo Tracker IoT Platform
 * ===========================================
 * 
 * This header defines the shared message structures
 * used for ESP-NOW communication between all nodes.
 * 
 * Include this file in all firmware projects.
 */

#ifndef ESPNOW_PROTOCOL_H
#define ESPNOW_PROTOCOL_H

#include <stdint.h>

// ===========================================
// Protocol Version
// ===========================================
#define PROTOCOL_VERSION 1

// ===========================================
// Node Types
// ===========================================
typedef enum {
    NODE_GATEWAY    = 0x00,  // Gateway/hub node
    NODE_TEMP       = 0x01,  // Temperature sensor
    NODE_RPM        = 0x02,  // RPM/tachometer
    NODE_VOLTAGE    = 0x03,  // Voltage sensor
    NODE_GPS        = 0x04,  // GPS receiver
    NODE_RELAY      = 0x05,  // Relay controller
    NODE_RGB        = 0x06,  // RGB LED controller
    NODE_MOTION     = 0x07,  // Motion/PIR sensor
    NODE_HUMIDITY   = 0x08,  // Humidity sensor
    NODE_PRESSURE   = 0x09,  // Pressure sensor
    NODE_GENERIC    = 0xFF   // Generic/custom
} NodeType;

// ===========================================
// Message Types
// ===========================================
typedef enum {
    MSG_SENSOR_DATA = 0x01,  // Sensor reading broadcast
    MSG_COMMAND     = 0x02,  // Command to node
    MSG_ACK         = 0x03,  // Acknowledgment
    MSG_DISCOVERY   = 0x04,  // Node discovery/announce
    MSG_HEARTBEAT   = 0x05,  // Keep-alive ping
    MSG_CONFIG      = 0x06,  // Configuration update
    MSG_OTA         = 0x07,  // OTA update control
    MSG_GPS_DATA    = 0x08   // GPS-specific data
} MessageType;

// ===========================================
// Context (Vehicle vs Home)
// ===========================================
typedef enum {
    CTX_VEHICLE = 0x01,
    CTX_HOME    = 0x02
} NodeContext;

// ===========================================
// Sensor Data Message (24 bytes)
// ===========================================
typedef struct {
    uint8_t   protocol_version;   // Protocol version
    uint8_t   msg_type;           // MessageType
    uint8_t   node_type;          // NodeType
    uint8_t   node_id;            // Unique node ID (0-255)
    uint16_t  sequence;           // Message sequence number
    uint16_t  reserved;           // Future use / alignment
    uint32_t  timestamp;          // millis() at send time
    float     values[3];          // Sensor values (12 bytes)
} __attribute__((packed)) SensorMessage;

// ===========================================
// GPS Data Message (32 bytes)
// ===========================================
typedef struct {
    uint8_t   protocol_version;
    uint8_t   msg_type;           // MSG_GPS_DATA
    uint8_t   node_type;          // NODE_GPS
    uint8_t   node_id;
    uint16_t  sequence;
    uint8_t   satellites;         // Number of satellites
    uint8_t   fix_quality;        // GPS fix quality (0-2)
    float     latitude;           // Degrees
    float     longitude;          // Degrees
    float     altitude;           // Meters
    float     speed;              // km/h or mph (configurable)
    float     heading;            // Degrees (0-360)
    uint16_t  hdop;               // Horizontal dilution * 100
    uint16_t  reserved;
} __attribute__((packed)) GpsMessage;

// ===========================================
// Command Message (16 bytes)
// ===========================================
typedef struct {
    uint8_t   protocol_version;
    uint8_t   msg_type;           // MSG_COMMAND
    uint8_t   target_node_type;   // Target NodeType
    uint8_t   target_node_id;     // Target node ID (0xFF = broadcast)
    uint8_t   command;            // Command code
    uint8_t   param1;             // Parameter 1
    uint16_t  param2;             // Parameter 2
    uint32_t  value;              // 32-bit value (e.g., RGB color)
    uint32_t  reserved;
} __attribute__((packed)) CommandMessage;

// ===========================================
// Command Codes
// ===========================================
typedef enum {
    CMD_PING        = 0x00,  // Request heartbeat
    CMD_RESET       = 0x01,  // Reset node
    CMD_RELAY_SET   = 0x10,  // Set relay state (param1=relay#, param2=0/1)
    CMD_RELAY_PULSE = 0x11,  // Pulse relay (param1=relay#, param2=ms)
    CMD_RGB_SET     = 0x20,  // Set RGB color (value=0xRRGGBB)
    CMD_RGB_EFFECT  = 0x21,  // Set RGB effect (param1=effect#)
    CMD_CONFIG_SET  = 0x30,  // Set config parameter
    CMD_OTA_BEGIN   = 0x40,  // Begin OTA update
    CMD_OTA_ABORT   = 0x41   // Abort OTA update
} CommandCode;

// ===========================================
// Discovery Message (20 bytes)
// ===========================================
typedef struct {
    uint8_t   protocol_version;
    uint8_t   msg_type;           // MSG_DISCOVERY
    uint8_t   node_type;          // NodeType
    uint8_t   node_id;
    uint8_t   context;            // NodeContext
    uint8_t   capabilities;       // Bitmask of features
    uint8_t   firmware_major;
    uint8_t   firmware_minor;
    uint8_t   mac[6];             // MAC address
    uint32_t  uptime;             // Seconds since boot
    uint16_t  free_heap;          // Free heap in KB
    uint16_t  reserved;
} __attribute__((packed)) DiscoveryMessage;

// ===========================================
// Capability Flags
// ===========================================
#define CAP_SENSOR      0x01  // Has sensors
#define CAP_ACTUATOR    0x02  // Has actuators (relay, LED)
#define CAP_DISPLAY     0x04  // Has display
#define CAP_GATEWAY     0x08  // Is a gateway node
#define CAP_OTA         0x10  // Supports OTA updates
#define CAP_CONFIG      0x20  // Supports remote config

// ===========================================
// Sensor Value Indices
// (for SensorMessage.values[])
// ===========================================

// Temperature node
#define TEMP_VAL_CELSIUS    0
#define TEMP_VAL_FAHRENHEIT 1
#define TEMP_VAL_HUMIDITY   2  // If combo sensor

// RPM node
#define RPM_VAL_RPM         0
#define RPM_VAL_FREQUENCY   1

// Voltage node
#define VOLT_VAL_VOLTAGE    0
#define VOLT_VAL_CURRENT    1  // If current sensor present
#define VOLT_VAL_POWER      2

// ===========================================
// Helper Macros
// ===========================================
#define BROADCAST_ID 0xFF

// Create a basic sensor message
#define INIT_SENSOR_MSG(msg, ntype, nid) do { \
    (msg).protocol_version = PROTOCOL_VERSION; \
    (msg).msg_type = MSG_SENSOR_DATA; \
    (msg).node_type = (ntype); \
    (msg).node_id = (nid); \
    (msg).sequence = 0; \
    (msg).reserved = 0; \
    (msg).timestamp = millis(); \
    (msg).values[0] = 0; \
    (msg).values[1] = 0; \
    (msg).values[2] = 0; \
} while(0)

#endif // ESPNOW_PROTOCOL_H
