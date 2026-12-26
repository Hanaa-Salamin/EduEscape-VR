
const accessToken = sessionStorage.getItem("accessToken");

if (!accessToken) {
    window.location.replace("index.html");
} else {
    initializeDashboard();
}

function initializeDashboard() {

    const logoutButton = document.getElementById("logoutButton");

    logoutButton.addEventListener("click", function () {
        sessionStorage.removeItem("accessToken");
        window.location.replace("index.html");
    });

    const navButtons = document.querySelectorAll(".nav-button");

    navButtons.forEach(function (button) {

        button.addEventListener("click", function () {

            const section = button.dataset.section;

            showSection(section);

            navButtons.forEach(function (item) {
                item.classList.remove("active");
            });

            button.classList.add("active");

        });

    });

    loadComponents();
    loadQuestions();
}

function showSection(section) {

    document.getElementById("homeSection").hidden =
        section !== "home";

    document.getElementById("componentsSection").hidden =
        section !== "components";

    document.getElementById("questionsSection").hidden =
        section !== "questions";

    showMessage("");

    if (section === "components") {
        loadComponents();
    }
    if (section === "questions") {
    loadQuestions();
}
}

// Display success and error messages

function showMessage(message, success = false) {

    const element = document.getElementById("dashboardMessage");

    element.textContent = message;
    element.classList.toggle("success", success);

    // The message is at the top of the page: make sure it is seen after saving a card further down
    if (message) {
        element.scrollIntoView({ block: "center" });
    }
}

// Load components from the backend

async function loadComponents() {

    const list = document.getElementById("componentsList");

    list.textContent = "Loading components...";

    try {

        const components = await apiRequest("/components");

        document.getElementById("componentCount").textContent =
            components.length;

        list.textContent = "";

        components.forEach(function (component) {
            renderComponent(component, list);
        });

    } catch (error) {

        list.textContent = "";
        showMessage(error.message);

    }

}

// Create a form for each component

function renderComponent(component, list) {

    const card = document.createElement("form");

    card.className = "content-card";

    card.innerHTML = `
        <h3 class="component-name"></h3>

        <div class="form-group">
            <label>Description</label>
            <textarea class="description" required></textarea>
        </div>

        <div class="form-group">
            <label>Function</label>
            <textarea class="function" required></textarea>
        </div>

        <div class="form-actions">
            <button type="submit">Save Changes</button>
            <button type="button" class="cancel-button">Cancel</button>
        </div>
    `;

    card.querySelector(".component-name").textContent =
        component.name;

    const description = card.querySelector(".description");
    const componentFunction = card.querySelector(".function");
    const saveButton = card.querySelector("button[type=submit]");
    const cancelButton = card.querySelector(".cancel-button");

    description.maxLength = 2000;
    componentFunction.maxLength = 2000;

    // Shows the last saved values (also used by Cancel)
    function showSavedValues() {
        description.value = component.description;
        componentFunction.value = component.function;
    }

    showSavedValues();

    cancelButton.addEventListener("click", function () {
        showSavedValues();
        showMessage("Changes discarded.", true);
    });

    card.addEventListener("submit", async function (event) {

        event.preventDefault();

        const updatedData = {
            description: description.value.trim(),
            function: componentFunction.value.trim()
        };

        if (!updatedData.description || !updatedData.function) {
            showMessage("All fields are required.");
            return;
        }

        saveButton.disabled = true;
        saveButton.textContent = "Saving...";

        showMessage("");

        try {

            const updatedComponent = await apiRequest(
                `/components/${component.componentId}`,
                "PUT",
                updatedData,
                true
            );

            component.description = updatedComponent.description;
            component.function = updatedComponent.function;
            showSavedValues();

            showMessage(
                `${component.name} updated successfully.`,
                true
            );

        } catch (error) {

            showMessage(error.message);

        } finally {

            saveButton.disabled = false;
            saveButton.textContent = "Save Changes";

        }

    });

    list.appendChild(card);
}


// Load questions from the backend

async function loadQuestions() {

    const list = document.getElementById("questionsList");

    list.textContent = "Loading questions...";

    try {

        const questions = await apiRequest(
            "/admin/questions",
            "GET",
            null,
            true
        );

        document.getElementById("questionCount").textContent =
            questions.length;

        list.textContent = "";

        questions.forEach(function (question, index) {
            renderQuestion(question, index, list);
        });

    } catch (error) {

        list.textContent = "";
        showMessage(error.message);

    }
}


// Create a form for each question

function renderQuestion(question, index, list) {

    const card = document.createElement("form");

    card.className = "content-card";

    card.innerHTML = `
        <h3 class="question-title">Question ${index + 1}</h3>

        <div class="form-group">
            <label>Question Text</label>
            <textarea class="question-text" required></textarea>
        </div>

        <div class="form-group">
            <label>Answer Options</label>
            <p>Select the correct answer.</p>
            <div class="options-list"></div>
        </div>

        <div class="form-actions">
            <button type="submit">Save Changes</button>
            <button type="button" class="cancel-button">Cancel</button>
        </div>
    `;

    const questionText = card.querySelector(".question-text");
    const optionsList = card.querySelector(".options-list");
    const saveButton = card.querySelector("button[type=submit]");
    const cancelButton = card.querySelector(".cancel-button");

    questionText.maxLength = 1000;
    questionText.value = question.questionText;

    const optionFields = [];

    question.options.forEach(function (option, optionIndex) {

        const row = document.createElement("div");

        row.className = "option-row";

        row.innerHTML = `
            <input type="radio" class="correct-option" required>
            <span>${String.fromCharCode(65 + optionIndex)}.</span>
            <input type="text" class="option-text" required>
        `;

        const radio = row.querySelector(".correct-option");
        const input = row.querySelector(".option-text");

        radio.name = `correct-${question.questionId}`;
        radio.checked = option.isCorrect;

        radio.setAttribute(
            "aria-label",
            `Mark option ${optionIndex + 1} as correct`
        );

        input.setAttribute(
            "aria-label",
            `Option ${optionIndex + 1}`
        );

        input.maxLength = 500;
        input.value = option.text;

        optionFields.push({
            optionId: option.optionId,
            input: input,
            radio: radio
        });

        optionsList.appendChild(row);

    });


    // Cancel: go back to the last saved values

    cancelButton.addEventListener("click", function () {

        questionText.value = question.questionText;

        question.options.forEach(function (option, optionIndex) {
            optionFields[optionIndex].input.value = option.text;
            optionFields[optionIndex].radio.checked = option.isCorrect;
        });

        showMessage("Changes discarded.", true);

    });


    // Update the question

    card.addEventListener("submit", async function (event) {

        event.preventDefault();

        const updatedData = {

            questionText: questionText.value.trim(),

            options: optionFields.map(function (field) {

                return {
                    optionId: field.optionId,
                    text: field.input.value.trim(),
                    isCorrect: field.radio.checked
                };

            })

        };


        // Validate the question and options

        if (!updatedData.questionText ||
            updatedData.options.some(option => !option.text)) {

            showMessage("All fields are required.");
            return;

        }

        if (updatedData.options.length !== 4) {

            showMessage("Exactly four options are required.");
            return;

        }

        const correctCount = updatedData.options.filter(
            option => option.isCorrect
        ).length;

        if (correctCount !== 1) {

            showMessage("Select exactly one correct answer.");
            return;

        }


        saveButton.disabled = true;
        saveButton.textContent = "Saving...";

        showMessage("");

        try {

            const result = await apiRequest(
                `/questions/${question.questionId}`,
                "PUT",
                updatedData,
                true
            );

            question.contentVersion = result.contentVersion;
            question.questionText = updatedData.questionText;
            question.options = updatedData.options;

            showMessage(
                result.message || "Question updated successfully.",
                true
            );

        } catch (error) {

            showMessage(error.message);

        } finally {

            saveButton.disabled = false;
            saveButton.textContent = "Save Changes";

        }

    });

    list.appendChild(card);

}
