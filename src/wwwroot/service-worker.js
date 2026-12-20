let subscriptionId;

async function getSubscriptionId() {
    return Number((await cookieStore.get("SubscriptionId"))?.value);
}

self.addEventListener('push', (event) => {
    event.waitUntil((async () => {
        const data = event.data.json();

        self.subscriptionId = await getSubscriptionId();

        if (self.subscriptionId === data.subscription.info.id) {
            const allClients = await clients.matchAll({
                type: "window",
                includeUncontrolled: true
            });

            for (const client of allClients) {
                client.postMessage(data);
            }
        } else {
            await fetch('/api/push/accept', {
                method: 'POST',
                body: event.data.text(),
                headers: {
                    'Content-Type': 'application/json'
                },
            });
        }
    })());
});

self.addEventListener("fetch", event => {
    event.waitUntil((async () => {
        self.subscriptionId = await getSubscriptionId();
    })());
});

self.addEventListener("pushsubscriptionchange", (event) => {
    event.waitUntil((async () => {
        const allClients = await clients.matchAll({
            type: "window",
            includeUncontrolled: true
        });

        for (const client of allClients) {
            try {
                await client.navigate(client.url);
            } catch (err) {
                console.warn(`Could not refresh client ${client.url}: ${err.message}`);
            }
        }
    })());
});