import axios from 'axios'

export const http = axios.create({
  baseURL: '/api',
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json',
  },
})

// 后端响应统一为 { code, message, data }，归一化出 msg 供前端使用
http.interceptors.response.use(
  (response): any => {
    const body = response.data as Record<string, unknown> | undefined
    if (body && typeof body === 'object' && 'msg' in body === false && 'message' in body) {
      return { ...body, msg: body.message }
    }
    return body
  },
  (error) => {
    return Promise.resolve({
      code: -1,
      msg: error?.message ?? '网络请求失败',
      data: null,
    })
  },
)
