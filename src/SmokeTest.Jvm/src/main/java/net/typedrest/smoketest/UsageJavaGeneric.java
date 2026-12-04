package net.typedrest.smoketest;

import net.typedrest.smoketest.generic.java.GenericSampleClient;
import net.typedrest.smoketest.generic.java.dtos.Contact;
import net.typedrest.smoketest.generic.java.dtos.DuplicateQuery;

import java.util.List;
import java.util.Map;

public final class UsageJavaGeneric {
    private UsageJavaGeneric() {}

    // Entity types with type arguments have to keep them, so the results come back typed rather than as raw lists and maps
    public static List<Contact> findDuplicates(GenericSampleClient client, int threshold) {
        return client.getDuplicates().invoke(new DuplicateQuery(threshold));
    }

    public static Map<String, List<Contact>> readFavorites(GenericSampleClient client) {
        return client.getFavorites().read();
    }

    public static List<String> readTags(GenericSampleClient client, String category) {
        return client.getTags().get(category).read();
    }

    public static void importContacts(GenericSampleClient client, List<Contact> contacts) {
        client.getImport_().invoke(contacts);
    }

    public static List<List<Contact>> readGroups(GenericSampleClient client) {
        return client.getGroups().readAll();
    }
}
