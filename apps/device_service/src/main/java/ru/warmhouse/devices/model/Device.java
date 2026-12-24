package ru.warmhouse.devices.model;

import java.time.Instant;
import java.util.Map;
import java.util.UUID;

public record Device(
        UUID id,
        UUID typeId,
        UUID houseId,
        UUID roomId,
        String serialNumber,
        String name,
        String firmwareVersion,
        Map<String, Object> specification,
        String lifecycleStatus,
        Instant registeredAt,
        Instant updatedAt
) {
}
