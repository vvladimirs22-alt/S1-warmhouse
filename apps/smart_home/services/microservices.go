package services

import (
	"bytes"
	"crypto/rand"
	"encoding/json"
	"fmt"
	"net/http"
	"time"

	"smarthome/models"
)

const (
	// MVP placeholders until Home Management and the device type catalogue exist.
	defaultTemperatureTypeID = "10000000-0000-0000-0000-000000000001"
	defaultHouseID           = "20000000-0000-0000-0000-000000000001"
)

// MicroserviceClient is the anti-corruption layer between the legacy sensor model
// and the contracts of Device Management and Telemetry.
type MicroserviceClient struct {
	deviceURL    string
	telemetryURL string
	httpClient   *http.Client
}

type deviceResponse struct {
	ID string `json:"id"`
}

type measurementResponse struct {
	Value      float64   `json:"value"`
	Quality    string    `json:"quality"`
	ObservedAt time.Time `json:"observedAt"`
}

func NewMicroserviceClient(deviceURL, telemetryURL string) *MicroserviceClient {
	return &MicroserviceClient{
		deviceURL: deviceURL, telemetryURL: telemetryURL,
		httpClient: &http.Client{Timeout: 2 * time.Second},
	}
}

func (c *MicroserviceClient) RegisterDevice(sensor models.Sensor) (string, error) {
	payload := map[string]any{
		"typeId": defaultTemperatureTypeID, "houseId": defaultHouseID,
		"serialNumber": fmt.Sprintf("legacy-sensor-%d", sensor.ID), "name": sensor.Name,
		"specification": map[string]any{"kind": "temperature_sensor", "measurementUnit": "celsius"},
	}
	var response deviceResponse
	if err := c.doJSON(http.MethodPost, c.deviceURL+"/api/v1/devices", payload, &response); err != nil {
		return "", err
	}
	return response.ID, nil
}

func (c *MicroserviceClient) DeleteDevice(externalID string) error {
	return c.doJSON(http.MethodDelete, c.deviceURL+"/api/v1/devices/"+externalID, nil, nil)
}

func (c *MicroserviceClient) SendMeasurement(externalID string, value float64, observedAt time.Time) error {
	payload := map[string]any{
		"measurementId": newUUID(), "deviceId": externalID, "metric": "temperature",
		"value": value, "unit": "celsius", "observedAt": observedAt.UTC(),
	}
	return c.doJSON(http.MethodPost, c.telemetryURL+"/ingestion/v1/telemetry/measurements", payload, nil)
}

func (c *MicroserviceClient) LatestMeasurement(externalID string) (float64, string, time.Time, error) {
	var response measurementResponse
	url := c.telemetryURL + "/api/v1/telemetry/devices/" + externalID + "/latest?metric=temperature"
	if err := c.doJSON(http.MethodGet, url, nil, &response); err != nil {
		return 0, "", time.Time{}, err
	}
	return response.Value, response.Quality, response.ObservedAt, nil
}

func (c *MicroserviceClient) doJSON(method, url string, payload any, target any) error {
	var body *bytes.Reader
	if payload == nil {
		body = bytes.NewReader(nil)
	} else {
		data, err := json.Marshal(payload)
		if err != nil {
			return err
		}
		body = bytes.NewReader(data)
	}
	req, err := http.NewRequest(method, url, body)
	if err != nil {
		return err
	}
	req.Header.Set("Content-Type", "application/json")
	resp, err := c.httpClient.Do(req)
	if err != nil {
		return err
	}
	defer resp.Body.Close()
	if resp.StatusCode < 200 || resp.StatusCode >= 300 {
		return fmt.Errorf("%s returned status %d", url, resp.StatusCode)
	}
	if target != nil && resp.StatusCode != http.StatusNoContent {
		return json.NewDecoder(resp.Body).Decode(target)
	}
	return nil
}

// newUUID creates an RFC 4122 UUID v4 without adding another dependency to the monolith.
func newUUID() string {
	value := make([]byte, 16)
	if _, err := rand.Read(value); err != nil {
		// The timestamp fallback keeps legacy writes working in the unlikely event
		// that the operating system random source is unavailable.
		now := time.Now().UnixNano()
		return fmt.Sprintf("%08x-%04x-4%03x-8%03x-%012x", uint32(now), uint16(now>>32), uint16(now>>48)&0xfff, uint16(now>>12)&0xfff, uint64(now)&0xffffffffffff)
	}
	value[6] = (value[6] & 0x0f) | 0x40
	value[8] = (value[8] & 0x3f) | 0x80
	return fmt.Sprintf("%08x-%04x-%04x-%04x-%012x",
		value[0:4], value[4:6], value[6:8], value[8:10], value[10:16])
}
