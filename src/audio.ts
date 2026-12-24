export function pcmToWavBlob(chunks: ArrayBuffer[], sampleRate: number): Blob {
  const dataLength = chunks.reduce((total, chunk) => total + chunk.byteLength, 0);
  const wav = new ArrayBuffer(44 + dataLength);
  const view = new DataView(wav);
  const writeText = (offset: number, value: string) => {
    for (let index = 0; index < value.length; index += 1) {
      view.setUint8(offset + index, value.charCodeAt(index));
    }
  };

  writeText(0, 'RIFF');
  view.setUint32(4, 36 + dataLength, true);
  writeText(8, 'WAVE');
  writeText(12, 'fmt ');
  view.setUint32(16, 16, true);
  view.setUint16(20, 1, true);
  view.setUint16(22, 1, true);
  view.setUint32(24, sampleRate, true);
  view.setUint32(28, sampleRate * 2, true);
  view.setUint16(32, 2, true);
  view.setUint16(34, 16, true);
  writeText(36, 'data');
  view.setUint32(40, dataLength, true);

  const output = new Uint8Array(wav, 44);
  let offset = 0;
  for (const chunk of chunks) {
    output.set(new Uint8Array(chunk), offset);
    offset += chunk.byteLength;
  }

  return new Blob([wav], { type: 'audio/wav' });
}

export async function audioBlobToWavBlob(audio: Blob, targetSampleRate = 16000): Promise<Blob> {
  const context = new AudioContext();
  try {
    const decoded = await context.decodeAudioData(await audio.arrayBuffer());
    const sourceChannels = Array.from(
      { length: decoded.numberOfChannels },
      (_, channel) => decoded.getChannelData(channel)
    );
    const sampleCount = Math.floor(decoded.length * targetSampleRate / decoded.sampleRate);
    const pcm = new Int16Array(sampleCount);
    const sampleRatio = decoded.sampleRate / targetSampleRate;

    for (let index = 0; index < sampleCount; index += 1) {
      const sourcePosition = index * sampleRatio;
      const firstSample = Math.floor(sourcePosition);
      const secondSample = Math.min(firstSample + 1, decoded.length - 1);
      const fraction = sourcePosition - firstSample;
      const mixedSample = sourceChannels.reduce((total, channel) => {
        const sample = channel[firstSample] * (1 - fraction) + channel[secondSample] * fraction;
        return total + sample / sourceChannels.length;
      }, 0);
      const clippedSample = Math.max(-1, Math.min(1, mixedSample));
      pcm[index] = clippedSample < 0 ? clippedSample * 0x8000 : clippedSample * 0x7fff;
    }

    return pcmToWavBlob([pcm.buffer], targetSampleRate);
  } finally {
    await context.close();
  }
}