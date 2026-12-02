using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Endpoints.Generic;
using TypedRest.CodeGeneration.Endpoints.Reactive;
using TypedRest.CodeGeneration.Endpoints.Rpc;
using TypedRest.CodeGeneration.Java;
using TypedRest.CodeGeneration.Jvm.Endpoints;
using TypedRest.CodeGeneration.Jvm.Model;
using TypedRest.CodeGeneration.Kotlin;

namespace TypedRest.CodeGeneration.Jvm;

/// <summary>
/// The JVM has no class literal for a generic type such as <c>List&lt;Contact&gt;</c>: <c>List&lt;Contact&gt;::class.java</c>
/// does not compile in Kotlin, and <c>List.class</c> in Java does not match <c>Class&lt;List&lt;Contact&gt;&gt;</c>.
/// Endpoints with such entity types have to be handed a <c>java.lang.reflect.Type</c> that keeps the type arguments instead.
/// </summary>
public class GenericEntityTypeFacts
{
    private static IOpenApiSchema ListOf(IOpenApiSchema items)
        => new OpenApiSchema {Type = JsonSchemaType.Array, Items = items};

    private static IOpenApiSchema MapOf(IOpenApiSchema values)
        => new OpenApiSchema {Type = JsonSchemaType.Object, AdditionalProperties = values};

    private static IOpenApiSchema ContactList => ListOf(Sample.ContactSchema);

    private static IEnumerable<IJvmType> Generate(string key, IEndpoint endpoint, bool withInterfaces = false)
    {
        var generator = new EndpointGenerator(
            new NamingStrategy("MyService", "my.service", "my.service.dtos", JvmIdentifier.Object),
            BuilderRegistry.Default) {WithInterfaces = withInterfaces};
        return generator.Generate(new EntryEndpoint {Children = {[key] = endpoint}});
    }

    private static string Kotlin(string key, IEndpoint endpoint, bool withInterfaces = false)
    {
        var writer = new KotlinWriter(JvmSerializer.For(JvmSerializer.Kotlinx));
        return string.Join("\n", Generate(key, endpoint, withInterfaces).Select(type =>
        {
            var output = new StringWriter();
            writer.WriteFile(output, type);
            return output.ToString();
        }));
    }

    private static string Java(string key, IEndpoint endpoint, string serializer = JvmSerializer.Jackson)
    {
        var writer = new JavaWriter(JvmSerializer.For(serializer));
        return string.Join("\n", Generate(key, endpoint).Select(type =>
        {
            var output = new StringWriter();
            writer.WriteFile(output, type);
            return output.ToString();
        }));
    }

    private static FunctionEndpoint DuplicatesFunction => new()
    {
        Uri = "./duplicates",
        RequestSchema = Sample.ContactSchema,
        ResponseSchema = ContactList
    };

    [Fact]
    public void KotlinPassesTypeOfGenericFunctionResult()
    {
        string source = Kotlin("duplicates", DuplicatesFunction);

        source.Should().Contain("import net.typedrest.javaTypeOf");
        source.Should().Contain(
            "FunctionEndpointImpl<Contact, List<Contact>>(this, \"./duplicates\", Contact::class.java, javaTypeOf<List<Contact>>())");
    }

    [Fact]
    public void JavaPassesTypeReferenceForGenericFunctionResult()
    {
        string source = Java("duplicates", DuplicatesFunction);

        source.Should().Contain("import tools.jackson.core.type.TypeReference;");
        source.Should().Contain(
            "new FunctionEndpointImpl<Contact, List<Contact>>(this, \"./duplicates\", Contact.class, new TypeReference<List<Contact>>() {}.getType())");
        source.Should().NotContain("List.class");
    }

    [Fact]
    public void JavaWithMoshiBuildsParameterizedType()
    {
        string source = Java("favorites", new ElementEndpoint {Uri = "./favorites", Schema = MapOf(ContactList)}, JvmSerializer.Moshi);

        source.Should().Contain("import com.squareup.moshi.Types;");
        source.Should().Contain(
            "Types.newParameterizedType(Map.class, String.class, Types.newParameterizedType(List.class, Contact.class))");
    }

    [Fact]
    public void KeepsClassLiteralsForNonGenericTypes()
    {
        var element = new ElementEndpoint {Uri = "./note", Schema = Sample.NoteSchema};

        string kotlin = Kotlin("note", element);
        kotlin.Should().Contain("ElementEndpointImpl(this, \"./note\", Note::class.java)");
        kotlin.Should().NotContain("javaTypeOf");

        string java = Java("note", element);
        java.Should().Contain("new ElementEndpointImpl<>(this, \"./note\", Note.class)");
        java.Should().NotContain("TypeReference");
    }

    [Fact]
    public void PassesTypeOfNestedGenericElement()
    {
        var element = new ElementEndpoint {Uri = "./favorites", Schema = MapOf(ContactList)};

        Kotlin("favorites", element).Should().Contain(
            "ElementEndpointImpl<Map<String, List<Contact>>>(this, \"./favorites\", javaTypeOf<Map<String, List<Contact>>>())");
        Java("favorites", element).Should().Contain(
            "new ElementEndpointImpl<Map<String, List<Contact>>>(this, \"./favorites\", new TypeReference<Map<String, List<Contact>>>() {}.getType())");
    }

    [Fact]
    public void PassesTypeOfGenericEntityToGeneratedClassConstructor()
    {
        var element = new ElementEndpoint
        {
            Uri = "./favorites",
            Schema = MapOf(ContactList),
            Children = {["clear"] = new ActionEndpoint {Uri = "./clear"}}
        };

        Kotlin("favorites", element).Should().Contain(
            "ElementEndpointImpl<Map<String, List<Contact>>>(referrer, \"./favorites\", javaTypeOf<Map<String, List<Contact>>>())");
        Java("favorites", element).Should().Contain(
            "super(referrer, \"./favorites\", new TypeReference<Map<String, List<Contact>>>() {}.getType());");
    }

    [Fact]
    public void PassesTypeOfGenericRpcEntities()
    {
        string producer = Kotlin("recent", new ProducerEndpoint {Uri = "./recent", Schema = ListOf(new OpenApiSchema {Type = JsonSchemaType.String})});
        producer.Should().Contain("ProducerEndpointImpl<List<String>>(this, \"./recent\", javaTypeOf<List<String>>())");

        string consumer = Java("import", new ConsumerEndpoint {Uri = "./import", Schema = ContactList});
        consumer.Should().Contain("new ConsumerEndpointImpl<List<Contact>>(this, \"./import\", new TypeReference<List<Contact>>() {}.getType())");
    }

    [Fact]
    public void PassesTypeOfGenericCollectionEntity()
    {
        var collection = new CollectionEndpoint {Uri = "./groups", Schema = ContactList};

        Kotlin("groups", collection).Should().Contain(
            "CollectionEndpointImpl<List<Contact>>(this, \"./groups\", javaTypeOf<List<Contact>>())");
        Java("groups", collection).Should().Contain(
            "new CollectionEndpointImpl<List<Contact>>(this, \"./groups\", new TypeReference<List<Contact>>() {}.getType())");
    }

    [Fact]
    public void PassesTypeOfGenericStreamingEntities()
    {
        Kotlin("feed", new StreamingEndpoint {Uri = "./feed", Schema = ContactList}).Should().Contain(
            "StreamingEndpointImpl<List<Contact>>(this, \"./feed\", javaTypeOf<List<Contact>>())");
        Java("events", new SseStreamingEndpoint {Uri = "./events", Schema = ContactList, EventType = "update"}).Should().Contain(
            "new SseStreamingEndpointImpl<List<Contact>>(this, \"./events\", new TypeReference<List<Contact>>() {}.getType(), \"update\")");
        Kotlin("status", new PollingEndpoint {Uri = "./status", Schema = ContactList}).Should().Contain(
            "PollingEndpointImpl<List<Contact>>(this, \"./status\", javaTypeOf<List<Contact>>())");
    }

    /// <summary>
    /// An element endpoint that needs no class of its own is created by the indexer's factory, which has to pass
    /// along its entity type just like an inline creation does.
    /// </summary>
    [Fact]
    public void IndexerFactoryPassesEntityTypeOfPlainElement()
    {
        var indexer = new IndexerEndpoint
        {
            Uri = "./tags",
            Element = new ElementEndpoint {Schema = ListOf(new OpenApiSchema {Type = JsonSchemaType.String})}
        };

        Kotlin("tags", indexer).Should().Contain(
            "IndexerEndpointImpl(this, \"./tags\") { elementReferrer, elementUri -> ElementEndpointImpl<List<String>>(elementReferrer, elementUri, javaTypeOf<List<String>>()) }");
        Java("tags", indexer).Should().Contain(
            "new IndexerEndpointImpl<>(this, \"./tags\", (elementReferrer, elementUri) -> new ElementEndpointImpl<List<String>>(elementReferrer, elementUri, new TypeReference<List<String>>() {}.getType()))");
    }

    /// <summary>
    /// An indexer of indexers nests one factory in another. Java does not let a lambda parameter shadow an enclosing one,
    /// so the outer factory needs parameter names of its own.
    /// </summary>
    [Fact]
    public void NestedIndexerFactoriesUseDistinctParameterNames()
    {
        var indexer = new IndexerEndpoint
        {
            Uri = "./grid",
            Element = new IndexerEndpoint {Element = new ElementEndpoint {Schema = Sample.NoteSchema}}
        };

        Java("grid", indexer).Should().Contain(
            "new IndexerEndpointImpl<>(this, \"./grid\", (elementReferrer2, elementUri2) -> new IndexerEndpointImpl<>(elementReferrer2, elementUri2, (elementReferrer, elementUri) -> new ElementEndpointImpl<>(elementReferrer, elementUri, Note.class)))");
        Kotlin("grid", indexer).Should().Contain(
            "IndexerEndpointImpl(this, \"./grid\") { elementReferrer2, elementUri2 -> IndexerEndpointImpl(elementReferrer2, elementUri2) { elementReferrer, elementUri -> ElementEndpointImpl(elementReferrer, elementUri, Note::class.java) } }");
    }

    [Fact]
    public void IndexerFactoryPassesClassOfPlainElement()
    {
        var indexer = new IndexerEndpoint
        {
            Uri = "./notes",
            Element = new ElementEndpoint {Schema = Sample.NoteSchema}
        };

        Java("notes", indexer).Should().Contain(
            "new IndexerEndpointImpl<>(this, \"./notes\", (elementReferrer, elementUri) -> new ElementEndpointImpl<>(elementReferrer, elementUri, Note.class))");
    }

    /// <summary>
    /// An element gets its URI from the factory, so a URI of its own (e.g. from an <c>x-typedrest</c> extension) must not be baked in.
    /// </summary>
    [Fact]
    public void IndexerFactoryIgnoresUriOfElement()
    {
        var indexer = new IndexerEndpoint
        {
            Uri = "./notes",
            Element = new ElementEndpoint {Uri = "./item", Schema = Sample.NoteSchema}
        };

        Java("notes", indexer).Should().Contain(
            "new IndexerEndpointImpl<>(this, \"./notes\", (elementReferrer, elementUri) -> new ElementEndpointImpl<>(elementReferrer, elementUri, Note.class))");
    }
}
