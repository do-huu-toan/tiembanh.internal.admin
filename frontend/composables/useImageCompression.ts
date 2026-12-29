const MAX_IMAGE_DIMENSION = 1920
const JPEG_QUALITY = 0.82
const MIN_COMPRESSION_SIZE = 1024 * 1024

export function useImageCompression() {
  const compressImage = async (file: File) => {
    if (!shouldCompress(file)) {
      return file
    }

    try {
      const image = await loadImage(file)
      const scale = Math.min(1, MAX_IMAGE_DIMENSION / Math.max(image.naturalWidth, image.naturalHeight))

      if (scale === 1 && file.size < MIN_COMPRESSION_SIZE) {
        return file
      }

      const canvas = document.createElement('canvas')
      canvas.width = Math.max(1, Math.round(image.naturalWidth * scale))
      canvas.height = Math.max(1, Math.round(image.naturalHeight * scale))

      const context = canvas.getContext('2d')
      if (!context) {
        return file
      }

      context.drawImage(image, 0, 0, canvas.width, canvas.height)
      const blob = await canvasToBlob(canvas, 'image/jpeg', JPEG_QUALITY)

      if (!blob || blob.size >= file.size) {
        return file
      }

      return new File([blob], replaceExtension(file.name, '.jpg'), {
        type: 'image/jpeg',
        lastModified: file.lastModified
      })
    } catch {
      return file
    }
  }

  const compressImages = (files: File[]) => Promise.all(files.map(compressImage))

  return {
    compressImage,
    compressImages
  }
}

function shouldCompress(file: File) {
  const normalizedType = file.type.toLowerCase()
  const normalizedName = file.name.toLowerCase()

  return normalizedType === 'image/jpeg'
    || normalizedType === 'image/heic'
    || normalizedType === 'image/heif'
    || normalizedName.endsWith('.jpg')
    || normalizedName.endsWith('.jpeg')
    || normalizedName.endsWith('.heic')
    || normalizedName.endsWith('.heif')
}

function loadImage(file: File) {
  return new Promise<HTMLImageElement>((resolve, reject) => {
    const image = new Image()
    const objectUrl = URL.createObjectURL(file)

    image.onload = () => {
      URL.revokeObjectURL(objectUrl)
      resolve(image)
    }
    image.onerror = () => {
      URL.revokeObjectURL(objectUrl)
      reject(new Error('Không đọc được ảnh.'))
    }
    image.src = objectUrl
  })
}

function canvasToBlob(canvas: HTMLCanvasElement, type: string, quality: number) {
  return new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, type, quality))
}

function replaceExtension(fileName: string, extension: string) {
  const dotIndex = fileName.lastIndexOf('.')
  return `${dotIndex > 0 ? fileName.slice(0, dotIndex) : fileName}${extension}`
}
