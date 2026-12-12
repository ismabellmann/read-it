import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import App from './App'

describe('app shell', () => {
  it('explains the private local-first purpose without claiming import is available', () => {
    render(<App />)

    expect(
      screen.getByRole('heading', { name: 'Make room for the story.' }),
    ).toBeTruthy()
    expect(screen.getByText(/will stay on your device/i)).toBeTruthy()
    expect(screen.getByText(/coming in the next step/i)).toBeTruthy()
  })
})
