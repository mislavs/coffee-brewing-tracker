import { defineConfig } from 'orval'

// Orval's default Fetch client parses binary responses as JSON.
const imageDownload = {
  mutator: { path: './src/lib/api/request.ts', name: 'requestBlob' },
}

export default defineConfig({
  coffeeTracker: {
    input: './openapi.json',
    output: {
      target: './src/lib/api/generated/index.ts',
      client: 'fetch',
      mode: 'tags-split',
      override: {
        operations: {
          GetBeanImage: imageDownload,
          GetRoasterLogo: imageDownload,
        },
      },
    },
  },
})
