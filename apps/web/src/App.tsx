import './App.css'

function App() {
  return (
    <div className="app-shell">
      <header className="site-header">
        <a className="wordmark" href="/" aria-label="read-it home">
          <span className="wordmark-mark" aria-hidden="true">
            r
          </span>
          <span>read-it</span>
        </a>
        <span className="privacy-label">Private by design</span>
      </header>

      <main className="welcome">
        <p className="eyebrow">A quieter way to read</p>
        <h1 aria-label="Make room for the story.">
          <span>Make room</span>
          <span>for the story.</span>
        </h1>
        <p className="intro">
          Your personal EPUB reader is taking shape. Books and reading files
          will stay on your device.
        </p>

        <section className="library-placeholder" aria-labelledby="library-title">
          <div className="book-glyph" aria-hidden="true">
            <span />
            <span />
          </div>
          <h2 id="library-title">Your library will live here</h2>
          <p>Local book import is coming in the next step.</p>
        </section>

        <p className="offline-note">
          <span className="status-dot" aria-hidden="true" />
          A simple, private reading space
        </p>
      </main>
    </div>
  )
}

export default App
