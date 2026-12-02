package net.typedrest.smoketest

import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import net.typedrest.smoketest.untyped.kotlin.dtos.Widget

// Generated for kotlinx.serialization, which has no serializer for Any, so untyped schemas have to use its JsonObject
fun roundTripWidget(): Widget {
    val widget = Widget(
        name = "Test",
        metadata = JsonObject(mapOf("owner" to JsonPrimitive("alice"))),
        settings = mapOf("build" to JsonObject(mapOf("parallel" to JsonPrimitive(true)))))
    return Json.decodeFromString<Widget>(Json.encodeToString(widget))
}

// Optional collections default to empty rather than to null
fun minimalWidget(): Widget =
    Widget(name = "Test")
