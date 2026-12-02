package net.typedrest.smoketest

import net.typedrest.smoketest.generic.kotlin.GenericSampleClient
import net.typedrest.smoketest.generic.kotlin.dtos.Contact
import net.typedrest.smoketest.generic.kotlin.dtos.DuplicateQuery

// Entity types with type arguments have to keep them, so the results come back typed rather than as raw lists and maps
fun findDuplicates(client: GenericSampleClient, threshold: Int): List<Contact>? =
    client.duplicates.invoke(DuplicateQuery(threshold = threshold))

fun readFavorites(client: GenericSampleClient): Map<String, List<Contact>> =
    client.favorites.read()

fun readTags(client: GenericSampleClient, category: String): List<String> =
    client.tags[category].read()

fun importContacts(client: GenericSampleClient, contacts: List<Contact>) =
    client.import_.invoke(contacts)

fun readGroups(client: GenericSampleClient): List<List<Contact>> =
    client.groups.readAll()
