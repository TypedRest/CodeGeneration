//! Every reactive kind, both standalone and as part of a collection.

use crate::reactive_sample::{
    ReactiveSampleClient,
    dtos::{Contact, ContactEvent, Note},
};
use futures_util::TryStreamExt;
use std::{pin::pin, time::Duration};
use typedrest::{Result, StartAt};

pub async fn watch_contact(client: &ReactiveSampleClient, id: &str) -> Result<Vec<ContactEvent>> {
    client.contacts().get(id)?.events().stream().try_collect().await
}

pub async fn poll_note(client: &ReactiveSampleClient, id: &str) -> Result<Option<Note>> {
    let note = client.contacts().get(id)?.note();
    pin!(note.stream()).try_next().await
}

pub async fn poke_and_stream_contacts(client: &ReactiveSampleClient, id: &str) -> Result<Vec<Contact>> {
    client.contacts().get(id)?.poke().invoke().await?;
    client.contacts().stream(StartAt::Tail(10)).try_collect().await
}

pub async fn poll_watched(client: &ReactiveSampleClient, id: &str) -> Result<Option<Contact>> {
    // The collection's element is a PollingEndpoint, not a plain ElementEndpoint
    let mut contact = client.watched().get(id)?;
    contact.set_polling_interval(Duration::from_secs(1));
    pin!(contact.stream()).try_next().await
}

pub async fn stream_all(client: &ReactiveSampleClient) -> Result<Vec<ContactEvent>> {
    let mut events: Vec<ContactEvent> = client.changes().stream(StartAt::default()).try_collect().await?;
    events.extend(client.updates().stream().try_collect::<Vec<_>>().await?);
    events.extend(client.log().stream().try_collect::<Vec<_>>().await?);
    Ok(events)
}
