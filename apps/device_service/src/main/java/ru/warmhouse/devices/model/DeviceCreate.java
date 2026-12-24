package ru.warmhouse.devices.model;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;

import java.util.Map;
import java.util.UUID;

public record DeviceCreate(
        @NotNull UUID typeId,
        @NotNull UUID houseId,
        UUID roomId,
        @NotBlank String serialNumber,
        @NotBlank String name,
        String firmwareVersion,
        @NotNull Map<String, Object> specification
) {
}
