import { initializeApp } from 'firebase/app'
import {
  getAuth,
  GoogleAuthProvider,
  onAuthStateChanged,
  signInWithPopup,
  signOut,
} from 'firebase/auth'
import {
  getFirestore,
  doc,
  getDoc,
  runTransaction,
  serverTimestamp,
} from 'firebase/firestore/lite'

export function google(config, saves, button, report) {
  const app = initializeApp(config),
    auth = getAuth(app),
    db = getFirestore(app)
  const provider = new GoogleAuthProvider()
  onAuthStateChanged(auth, async (user) => {
    button.disabled = true
    const ref = user ? doc(db, 'vroomSaves', user.uid) : null
    await saves.connect(user, {
      async read() {
        return (await getDoc(ref)).data()
      },
      async commit(drive, revision) {
        return runTransaction(db, async (tx) => {
          const saved = await tx.get(ref)
          if ((saved.data()?.revision ?? 0) !== revision)
            throw new Error('conflict')
          tx.set(ref, {
            drive,
            revision: revision + 1,
            updatedAt: serverTimestamp(),
          })
          return revision + 1
        })
      },
    })
    if (auth.currentUser !== user) return
    button.textContent = user ? 'Sign out' : 'Sign in with Google'
    button.disabled = false
  })
  button.onclick = async () => {
    button.disabled = true
    try {
      if (auth.currentUser) await signOut(auth)
      else await signInWithPopup(auth, provider)
    } catch {
      report('Account change cancelled or unavailable')
      button.disabled = false
    }
  }
}
