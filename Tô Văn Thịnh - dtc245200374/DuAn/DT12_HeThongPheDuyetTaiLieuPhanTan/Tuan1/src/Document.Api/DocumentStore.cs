sealed class DocumentStore
{
    private readonly Dictionary<Guid, DocumentDto> documents = new();
    public DocumentDto[] All() => documents.Values.ToArray();
    public DocumentDto? Find(Guid id) => documents.GetValueOrDefault(id);
    public void Save(DocumentDto document) => documents[document.Id] = document;
}
