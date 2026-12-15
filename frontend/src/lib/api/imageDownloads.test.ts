import { afterEach, expect, it, vi } from 'vitest'
import { getBeanImage } from './generated/beans/beans'
import { getRoasterLogo } from './generated/roasters/roasters'

afterEach(() => vi.unstubAllGlobals())

it.each([
  ['bean image', getBeanImage, 'image/png'],
  ['roaster logo', getRoasterLogo, 'image/webp'],
] as const)('downloads the %s as binary data', async (_, download, type) => {
  const bytes = new Uint8Array([0x89, 0x50, 0x00, 0xff])
  vi.stubGlobal(
    'fetch',
    vi.fn().mockResolvedValue(new Response(bytes, { headers: { 'Content-Type': type } })),
  )

  const { data, status } = await download('test-id')

  expect(status).toBe(200)
  expect(data.type).toBe(type)
  expect(new Uint8Array(await data.arrayBuffer())).toEqual(bytes)
})

it('reports image download failures using the API problem details', async () => {
  vi.stubGlobal(
    'fetch',
    vi.fn().mockResolvedValue(Response.json({ title: 'Image not found.' }, { status: 404 })),
  )

  await expect(getBeanImage('missing')).rejects.toMatchObject({
    status: 404,
    message: 'Image not found.',
  })
})
