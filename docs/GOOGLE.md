# Optional Google cloud saves

Vroom runs locally without a Google account. The public Firebase web configuration has deliberately been left blank.

1. Register a web app in your Firebase project. Enable Google in Authentication and add the actual hostnames you use to Authorized domains, including localhost or 127.0.0.1 for development. See [Google sign-in on the web](https://firebase.google.com/docs/auth/web/google-signin).
2. Create a Firestore database. Publish the vroomSaves match from [firestore.rules](../firestore.rules) within your existing database rules. Preserve unrelated rules and remove broad permissions that would also cover these documents. See [Firestore rules conditions](https://firebase.google.com/docs/firestore/security/rules-conditions).
3. Copy .env.example to .env.local. Set VITE_FIREBASE_CONFIG to the public web app JSON, including apiKey, projectId, authDomain and appId. Never put a service account or private key into a browser build. Restart Vite or rebuild for hosting.
4. In Simulation open Services, sign in and drive. Wait for Cloud saved before changing devices. Check a second browser restores the same vehicle and distance, and verify a different account cannot read or write the first user's document.

Each account has a single drive at vroomSaves/{uid}. The first login seeds a new account from the local guest drive. An existing cloud drive is authoritative when signing in. Signing out restores the guest slot. Local progress is written first. Transient failures retry on the next save. If another device has already advanced the revision, writes pause to avoid clobbering it. Signing out and back in loads the newer server copy. As with any online save, closing a tab before an upload completes may lose the latest changes on another device.
