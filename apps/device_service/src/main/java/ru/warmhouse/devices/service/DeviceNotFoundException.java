package ru.warmhouse.devices.service;

import java.util.UUID;

public class DeviceNotFoundException extends RuntimeException {
    public DeviceNotFoundException(UUID id) {
        super("device " + id + " not found");
    }
}
