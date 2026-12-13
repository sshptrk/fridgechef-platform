variable "project_name" {
  description = "Назва проєкту для іменування та маркування ресурсів"
  type        = string
  default     = "fridgechef"
}

variable "vpc_subnet_cidr" {
  description = "CIDR-діапазон ізольованої приватної мережі (аналог VPC)"
  type        = string
  default     = "10.20.0.0/24"
}

variable "server_private_ip" {
  description = "Фіксована внутрішня IP-адреса сервера в приватній мережі"
  type        = string
  default     = "10.20.0.10"
}

variable "ssh_host_port" {
  description = "Зовнішній порт хоста для SSH-підключення (2222 -> 22)"
  type        = number
  default     = 2222
}

variable "http_host_port" {
  description = "Зовнішній порт хоста для веб-трафіку (8088 -> 80)"
  type        = number
  default     = 8088
}

variable "admin_cidr" {
  description = "Дозволена адреса адміністратора для SSH-доступу (принцип найменших привілеїв)"
  type        = string
  default     = "127.0.0.1"
}

variable "ssh_public_key_path" {
  description = "Шлях до публічного SSH-ключа адміністратора"
  type        = string
}
