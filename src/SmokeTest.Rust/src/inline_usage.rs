//! Inline request and response bodies get types named after their endpoint, with nested inline schemas named after those.

use crate::inline_sample::{
    InlineSampleClient,
    dtos::{
        DuplicatesRequest, DuplicatesResponseMatch, InviteRequest, InviteRequestDelivery, InviteRequestDeliveryChannel,
        InviteResponseStatus,
    },
};
use typedrest::Result;

pub async fn invite(client: &InlineSampleClient, id: &str) -> Result<Option<InviteResponseStatus>> {
    let request = InviteRequest {
        message: "Let's share contacts".into(),
        delivery: Some(InviteRequestDelivery { channel: Some(InviteRequestDeliveryChannel::Email) }),
    };
    Ok(client.contacts().get(id)?.invite().invoke(&request).await?.status)
}

pub async fn find_duplicates(client: &InlineSampleClient) -> Result<Option<Vec<DuplicatesResponseMatch>>> {
    Ok(client.duplicates().invoke(&DuplicatesRequest { threshold: Some(80) }).await?.matches)
}
