// A guest drive and each signed-in drive have distinct local slots. Never use a
// cached identity to send a drive before reading that user's server revision.
export function saveManager({ store, restore, report }) {
  let slot = 'vroom.valley',
    remote = null,
    revision = 0,
    generation = 0
  let pending,
    busy = false
  const read = (key) => {
    try {
      return JSON.parse(store.getItem(key))
    } catch {
      return null
    }
  }
  function local(data) {
    try {
      store.setItem(slot, JSON.stringify(data))
    } catch {
      report('Local storage unavailable')
    }
  }
  async function flush() {
    if (!remote || busy) return
    const id = generation
    busy = true
    try {
      while (pending && id === generation) {
        const data = pending
        pending = null
        const result = await remote.commit(data, revision)
        if (id !== generation) return
        revision = result
        report('Cloud saved')
      }
    } catch (e) {
      if (id !== generation) return
      if (e.message === 'conflict') remote = null
      report(
        e.message === 'conflict'
          ? 'Newer cloud save · Reconnect to load'
          : 'Saved locally · Sync paused',
      )
    } finally {
      if (id === generation) busy = false
    }
  }
  return {
    read: () => read(slot),
    write(data) {
      local(data)
      if (remote) {
        pending = data
        void flush()
      }
    },
    async connect(user, backend) {
      const id = ++generation
      pending = null
      busy = false
      remote = null
      if (!user) {
        if (slot !== 'vroom.valley') {
          slot = 'vroom.valley'
          restore(read(slot))
        }
        report('Guest · Saved on device')
        return
      }
      const next = 'vroom.user.' + user.uid
      report('Loading account…')
      try {
        const record = await backend.read()
        if (id !== generation) return
        const drive =
          record?.drive ??
          read(next) ??
          (slot === 'vroom.valley' ? read(slot) : null)
        slot = next
        revision = record?.revision ?? 0
        remote = backend
        if (drive) {
          local(drive)
          restore(drive)
        } else restore(null)
        report('Cloud connected')
        if (!record && drive) {
          pending = drive
          void flush()
        }
      } catch {
        if (id === generation) report('Cloud unavailable · Local saves only')
      }
    },
  }
}
