use crate::{
    own_dtos_sample::OwnDtosSampleClient,
    sample::{
        SampleClient,
        dtos::{Contact, Note},
    },
};
use typedrest::{EntryEndpoint, HandledResponse, Result};

pub fn configured_client(uri: &str) -> Result<SampleClient> {
    Ok(EntryEndpoint::builder(uri).basic_auth("user", "password").build()?.into())
}

pub async fn read_all_contacts(client: &SampleClient) -> Result<Vec<Contact>> {
    client.contacts().read_all().await
}

pub async fn read_note(client: &SampleClient, id: &str) -> Result<Note> {
    client.contacts().get(id)?.note().read().await
}

pub async fn write_note(client: &SampleClient, id: &str, note: &Note) -> Result<()> {
    client.contacts().get(id)?.note().set(note).await.map(drop)
}

pub async fn poke_and_download(client: &SampleClient, contact: &Contact) -> Result<HandledResponse> {
    let element = client.contacts().get_for(contact)?;
    element.poke().invoke().await?;
    element.picture().download().await
}

pub async fn create_contact(client: &SampleClient, contact: &Contact) -> Result<Option<Note>> {
    let Some(created) = client.contacts().create(contact).await? else { return Ok(None) };
    created.note().read().await.map(Some)
}

pub async fn read_own_dtos(client: &OwnDtosSampleClient) -> Result<Vec<Contact>> {
    client.contacts().with_id(|x| x.id.clone().unwrap_or_default()).read_all().await
}

#[test]
fn uris() {
    let client = SampleClient::new("http://localhost/api").unwrap();
    let contacts = client.contacts();
    assert_eq!(contacts.get("a").unwrap().note().uri().as_str(), "http://localhost/api/contacts/a/note");

    let contact = Contact { id: Some("b".into()), ..Default::default() };
    assert_eq!(contacts.get_for(&contact).unwrap().uri().as_str(), "http://localhost/api/contacts/b");
    assert!(contacts.get_for(&Contact::default()).is_err());
}

#[test]
fn serialization() {
    let contact = Contact { id: None, first_name: "John".into(), last_name: "Doe".into() };
    let json = r#"{"firstName":"John","lastName":"Doe"}"#;
    assert_eq!(serde_json::to_string(&contact).unwrap(), json);
    assert_eq!(serde_json::from_str::<Contact>(json).unwrap(), contact);
    assert!(serde_json::from_str::<Contact>(r#"{"firstName":"John"}"#).is_err());
}
