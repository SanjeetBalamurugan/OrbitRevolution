extends Node

@onready var play_button: Button = $PlayButton
@onready var sfx_click: AudioStreamPlayer2D = $SFX/sfx_click
@onready var sfx_btn_click: AudioStreamPlayer2D = $SFX/sfx_btn_click

# Called when the node enters the scene tree for the first time.
func _ready() -> void:
	pass # Replace with function body.


# Called every frame. 'delta' is the elapsed time since the previous frame.
func _process(delta: float) -> void:
	pass


func _on_play_button_pressed() -> void:
	sfx_btn_click.reparent(get_tree().root)
	sfx_btn_click.finished.connect(sfx_btn_click.queue_free)
	if not sfx_btn_click.playing:
		sfx_btn_click.play()
	
	get_tree().change_scene_to_file("res://Source/Level1/Level1.tscn")


func _on_play_button_mouse_entered() -> void:
	print("Hovered")
	if (!play_button.disabled):
		sfx_click.pitch_scale = randf_range(0.95, 1.05)
		sfx_click.play()
