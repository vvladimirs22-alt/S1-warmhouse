package ru.warmhouse.devices.service;

import org.springframework.stereotype.Service;
import ru.warmhouse.devices.model.Device;
import ru.warmhouse.devices.model.DeviceCreate;
import ru.warmhouse.devices.model.DevicePatch;

import java.time.Instant;
import java.util.Comparator;
import java.util.List;
import java.util.UUID;
import java.util.concurrent.ConcurrentHashMap;

@Service
public class DeviceService {
    private final ConcurrentHashMap<UUID, Device> devices = new ConcurrentHashMap<>();

    public Device create(DeviceCreate request) {
        boolean serialExists = devices.values().stream()
                .anyMatch(device -> device.serialNumber().equals(request.serialNumber()));
        if (serialExists) {
            throw new IllegalStateException("serial number is already registered");
        }

        Instant now = Instant.now();
        Device device = new Device(UUID.randomUUID(), request.typeId(), request.houseId(), request.roomId(),
                request.serialNumber(), request.name(), request.firmwareVersion(), request.specification(),
                "active", now, now);
        devices.put(device.id(), device);
        return device;
    }

    public List<Device> findAll() {
        return devices.values().stream()
                .sorted(Comparator.comparing(Device::registeredAt))
                .toList();
    }

    public Device findById(UUID id) {
        Device device = devices.get(id);
        if (device == null) {
            throw new DeviceNotFoundException(id);
        }
        return device;
    }

    public Device update(UUID id, DevicePatch patch) {
        Device current = findById(id);
        Device updated = new Device(current.id(), current.typeId(), current.houseId(), current.roomId(),
                current.serialNumber(), valueOrCurrent(patch.name(), current.name()),
                valueOrCurrent(patch.firmwareVersion(), current.firmwareVersion()), current.specification(),
                valueOrCurrent(patch.lifecycleStatus(), current.lifecycleStatus()), current.registeredAt(), Instant.now());
        devices.put(id, updated);
        return updated;
    }

    public void delete(UUID id) {
        if (devices.remove(id) == null) {
            throw new DeviceNotFoundException(id);
        }
    }

    private String valueOrCurrent(String value, String current) {
        return value == null || value.isBlank() ? current : value;
    }
}
