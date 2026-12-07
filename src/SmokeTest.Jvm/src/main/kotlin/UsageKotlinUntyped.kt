package net.typedrest.smoketest

import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import net.typedrest.smoketest.untyped.kotlin.dtos.Pet
import net.typedrest.smoketest.untyped.kotlin.dtos.PetPetType
import net.typedrest.smoketest.untyped.kotlin.dtos.Widget

// Generated for kotlinx.serialization, which has no serializer for Any, so untyped schemas have to use its JsonObject
fun roundTripWidget(): Widget {
    val widget = Widget(
        name = "Test",
        metadata = JsonObject(mapOf("owner" to JsonPrimitive("alice"))),
        settings = mapOf("build" to JsonObject(mapOf("parallel" to JsonPrimitive(true)))))
    return Json.decodeFromString<Widget>(Json.encodeToString(widget))
}

fun minimalWidget(): Widget {
    val widget = Widget(name = "Test")
    val json = Json.encodeToString(widget)
    check("\"owners\":[]" in json && "\"quotas\":{}" in json) { "Empty required collections missing from $json" }
    check("tags" !in json) { "Unset optional collection present in $json" }
    return widget
}

fun widgetTagCount(widget: Widget): Int =
    widget.tags?.size ?: 0

// The oneOf variants are merged into one class, with the discriminator telling them apart
fun roundTripPet(): Pet {
    val pet = Pet(petType = PetPetType.CAT, lives = 9)
    return Json.decodeFromString<Pet>(Json.encodeToString(pet))
}
