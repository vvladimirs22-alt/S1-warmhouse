package ru.warmhouse.devices.api;

import jakarta.validation.Valid;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.servlet.support.ServletUriComponentsBuilder;
import ru.warmhouse.devices.model.Device;
import ru.warmhouse.devices.model.DeviceCreate;
import ru.warmhouse.devices.model.DevicePatch;
import ru.warmhouse.devices.service.DeviceService;

import java.net.URI;
import java.util.List;
import java.util.Map;
import java.util.UUID;

@RestController
public class DeviceController {
    private final DeviceService deviceService;

    public DeviceController(DeviceService deviceService) {
        this.deviceService = deviceService;
    }

    @GetMapping("/health")
    public Map<String, String> health() {
        return Map.of("status", "ok");
    }

    @PostMapping("/api/v1/devices")
    public ResponseEntity<Device> create(@Valid @RequestBody DeviceCreate request) {
        Device device = deviceService.create(request);
        URI location = ServletUriComponentsBuilder.fromCurrentRequest().path("/{id}")
                .buildAndExpand(device.id()).toUri();
        return ResponseEntity.created(location).body(device);
    }

    @GetMapping("/api/v1/devices")
    public Map<String, Object> findAll() {
        List<Device> devices = deviceService.findAll();
        return Map.of("items", devices, "nextCursor", "");
    }

    @GetMapping("/api/v1/devices/{id}")
    public Device findById(@PathVariable UUID id) {
        return deviceService.findById(id);
    }

    @PatchMapping("/api/v1/devices/{id}")
    public Device update(@PathVariable UUID id, @RequestBody DevicePatch patch) {
        return deviceService.update(id, patch);
    }

    @DeleteMapping("/api/v1/devices/{id}")
    @ResponseStatus(HttpStatus.NO_CONTENT)
    public void delete(@PathVariable UUID id) {
        deviceService.delete(id);
    }
}
